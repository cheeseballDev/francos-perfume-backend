using ClosedXML.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionImportResult
    {
        public int Created { get; set; }
        public int Skipped { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    public class TransactionImportService
    {
        private static readonly Regex ProductEntry = new(@"\s*([^,;]+?)\s*\((?:Qty:\s*|x\s*)(\d+)\)\s*(?:[,;]|$)", RegexOptions.IgnoreCase);
        private static readonly Regex EmployeeIdInLabel = new(@"\(([^()]+)\)\s*$");

        private readonly DatabaseContext dbContext;
        private readonly POSInventoryService inventoryService;

        public TransactionImportService(DatabaseContext dbContext, POSInventoryService inventoryService)
        {
            this.dbContext = dbContext;
            this.inventoryService = inventoryService;
        }

        private class NewSale
        {
            public int Row { get; set; }
            public AccountProfiles Employee { get; set; } = null!;
            public string PaymentMethod { get; set; } = "";
            public Discounts? Discount { get; set; }
            public List<SalesOrderItemDTO> Items { get; set; } = new();
            public DateTime TimestampUtc { get; set; }
            public decimal Total { get; set; }
            public string? ReferenceNumber { get; set; }
        }

        public async Task<TransactionImportResult> ImportTransactions(IFormFile file, ClaimsGetter claims)
        {
            var result = new TransactionImportResult();

            XLWorkbook workbook;
            try
            {
                var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                stream.Position = 0;
                workbook = new XLWorkbook(stream);
            }
            catch
            {
                result.Errors.Add("The file could not be read. Upload the .xlsx file exported from the system or the import template.");
                return result;
            }

            using (workbook)
            {
                var sheet = workbook.Worksheets.FirstOrDefault(w => w.Name == TransactionWorkbook.DataSheet) ?? workbook.Worksheets.First();
                var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;

                var allBranches = TransactionWorkbook.CanSeeAllBranches(claims);
                int.TryParse(claims.BranchId, out var userBranchId);

                var employees = await dbContext.EmployeeProfiles
                    .Include(e => e.EmployeeAuths)
                    .Include(e => e.Branch)
                    .ToListAsync();
                var products = await dbContext.Products.ToListAsync();
                var inventoryKeys = (await dbContext.Inventories.Select(i => new { i.ProductId, i.BranchId }).ToListAsync())
                    .Select(i => (i.ProductId, i.BranchId)).ToHashSet();
                var discounts = await dbContext.Discounts.ToListAsync();
                var existingIds = (await dbContext.SalesOrders.Select(s => new { s.SalesOrderId, s.SalesOrderDisplayId }).ToListAsync())
                    .SelectMany(s => new[] { s.SalesOrderId.ToString(), s.SalesOrderDisplayId ?? "" })
                    .Where(id => id != "")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                var importedSales = (await dbContext.SalesOrders
                        .Where(s => s.ImportTimestamp != null)
                        .Select(s => new { s.EmployeeId, s.SalesTimestamp, s.TotalAmount })
                        .ToListAsync())
                    .Select(s => (s.EmployeeId, s.SalesTimestamp, Math.Round(s.TotalAmount, 2)))
                    .ToHashSet();

                var sales = new List<NewSale>();

                for (int row = 2; row <= lastRow; row++)
                {
                    string Text(int col) => sheet.Cell(row, col).GetFormattedString()?.Trim() ?? "";

                    var id = Text(TransactionWorkbook.ColId);
                    var processedBy = Text(TransactionWorkbook.ColProcessedBy);
                    var paymentText = Text(TransactionWorkbook.ColPayment);
                    var discountText = Text(TransactionWorkbook.ColDiscount);
                    var productText = Text(TransactionWorkbook.ColProducts);
                    var dateCell = sheet.Cell(row, TransactionWorkbook.ColDate);
                    var amountCell = sheet.Cell(row, TransactionWorkbook.ColAmount);
                    var reference = Text(TransactionWorkbook.ColReference);

                    bool isBlank = id == "" && processedBy == "" && paymentText == "" && productText == "" && dateCell.IsEmpty() && amountCell.IsEmpty();
                    if (isBlank) continue;

                    if (id != "")
                    {
                        if (existingIds.Contains(id)) { result.Skipped++; continue; }
                        result.Errors.Add($"Row {row}: Sales Order ID '{id}' is not in the system. Leave Sales Order ID empty for a new sale.");
                        continue;
                    }

                    var errorsBefore = result.Errors.Count;
                    var sale = new NewSale { Row = row };

                    var employee = FindEmployee(employees, processedBy);
                    if (processedBy == "") result.Errors.Add($"Row {row}: Processed By is required.");
                    else if (employee == null) result.Errors.Add($"Row {row}: Processed By '{processedBy}' is not an employee. Pick a name from the dropdown.");
                    else if (!string.Equals(employee.EmployeeAuths?.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase)) result.Errors.Add($"Row {row}: '{processedBy}' is not an active account.");
                    else if (employee.Branch == null || employee.Branch.IsWarehouse) result.Errors.Add($"Row {row}: '{processedBy}' does not belong to a store branch.");
                    else if (!allBranches && employee.BranchId != userBranchId) result.Errors.Add($"Row {row}: '{processedBy}' is from another branch. You can only import sales for your own branch.");
                    else sale.Employee = employee;

                    var payment = TransactionWorkbook.PaymentMethods.FirstOrDefault(p => string.Equals(p, paymentText, StringComparison.OrdinalIgnoreCase));
                    if (payment == null) result.Errors.Add($"Row {row}: Payment Method must be CASH or GCASH.");
                    else sale.PaymentMethod = payment;

                    if (payment == "GCASH" && reference == "") result.Errors.Add($"Row {row}: GCash Reference No. is required for GCASH payments.");
                    sale.ReferenceNumber = reference == "" ? null : reference;

                    if (discountText != "" && !string.Equals(discountText, TransactionWorkbook.NoDiscount, StringComparison.OrdinalIgnoreCase) && !string.Equals(discountText, "N/A", StringComparison.OrdinalIgnoreCase))
                    {
                        var discount = discounts.FirstOrDefault(d => string.Equals(d.DiscountName, discountText, StringComparison.OrdinalIgnoreCase));
                        if (discount == null) result.Errors.Add($"Row {row}: Discount '{discountText}' does not exist. Pick one from the dropdown or None.");
                        else if (string.Equals(discount.DiscountStatus, "ARCHIVED", StringComparison.OrdinalIgnoreCase)) result.Errors.Add($"Row {row}: Discount '{discountText}' is archived.");
                        else sale.Discount = discount;
                    }

                    if (productText == "") result.Errors.Add($"Row {row}: Product List is required.");
                    else
                    {
                        var matches = ProductEntry.Matches(productText);
                        var leftover = ProductEntry.Replace(productText, "").Trim(' ', ',', ';');
                        if (matches.Count == 0 || leftover != "")
                            result.Errors.Add($"Row {row}: Product List must look like 'Product Name (Qty: 2), Other Product (Qty: 1)'.");
                        foreach (Match m in matches)
                        {
                            var name = m.Groups[1].Value.Trim();
                            var qty = int.Parse(m.Groups[2].Value);
                            var product = products.FirstOrDefault(p => string.Equals(p.ProductName.Trim(), name, StringComparison.OrdinalIgnoreCase));
                            if (product == null) { result.Errors.Add($"Row {row}: Product '{name}' does not exist. Copy the name from the Products tab."); continue; }
                            if (qty <= 0) { result.Errors.Add($"Row {row}: Quantity for '{name}' must be at least 1."); continue; }
                            if (sale.Employee != null && !inventoryKeys.Contains((product.ProductId, sale.Employee.BranchId)))
                            { result.Errors.Add($"Row {row}: '{name}' is not in the inventory of {sale.Employee.Branch?.BranchLocation}."); continue; }
                            var existing = sale.Items.FirstOrDefault(i => i.ProductId == product.ProductId);
                            if (existing != null) existing.Quantity += qty;
                            else sale.Items.Add(new SalesOrderItemDTO { ProductId = product.ProductId, Quantity = qty });
                        }
                    }

                    DateTime? phDate = null;
                    if (!dateCell.IsEmpty())
                    {
                        if (dateCell.TryGetValue<DateTime>(out var d)) phDate = d;
                        else if (DateTime.TryParse(dateCell.GetString(), out var d2)) phDate = d2;
                    }
                    if (phDate == null) result.Errors.Add($"Row {row}: Transaction Date is required, e.g. 2026-11-03 14:30.");
                    else
                    {
                        sale.TimestampUtc = FilipinoTime.PhLocalToUtc(phDate.Value);
                        if (sale.TimestampUtc > DateTime.UtcNow.AddMinutes(5)) result.Errors.Add($"Row {row}: Transaction Date cannot be in the future.");
                    }

                    decimal? typedAmount = null;
                    if (!amountCell.IsEmpty())
                    {
                        if (amountCell.TryGetValue<decimal>(out var amount)) typedAmount = amount;
                        else result.Errors.Add($"Row {row}: Amount must be a number.");
                    }

                    if (result.Errors.Count != errorsBefore) continue;

                    var subtotal = sale.Items.Sum(i => products.First(p => p.ProductId == i.ProductId).ProductPrice * i.Quantity);
                    sale.Total = Math.Round(ApplyDiscount(subtotal, sale.Discount), 2);

                    if (typedAmount.HasValue && Math.Abs(typedAmount.Value - sale.Total) > 0.01m)
                    {
                        result.Errors.Add($"Row {row}: Amount is {typedAmount.Value:N2} but the products and discount add up to {sale.Total:N2}. Fix the Amount or leave it empty.");
                        continue;
                    }

                    if (importedSales.Contains((sale.Employee.EmployeeId, sale.TimestampUtc, sale.Total)))
                    {
                        result.Skipped++;
                        continue;
                    }

                    sales.Add(sale);
                }

                var duplicatesInFile = sales
                    .GroupBy(s => (s.Employee.EmployeeId, s.TimestampUtc, Items: string.Join("|", s.Items.OrderBy(i => i.ProductId).Select(i => $"{i.ProductId}x{i.Quantity}"))))
                    .Where(g => g.Count() > 1);
                foreach (var g in duplicatesInFile)
                    result.Errors.Add($"Rows {string.Join(", ", g.Select(s => s.Row))}: the same sale is entered more than once.");

                if (result.Errors.Any()) return result;

                await using var transaction = await dbContext.Database.BeginTransactionAsync();
                try
                {
                    foreach (var sale in sales)
                    {
                        var order = new SalesOrder
                        {
                            EmployeeId = sale.Employee.EmployeeId,
                            BranchId = sale.Employee.BranchId,
                            SalesTimestamp = sale.TimestampUtc,
                            ImportTimestamp = DateTime.UtcNow
                        };
                        dbContext.SalesOrders.Add(order);
                        await dbContext.SaveChangesAsync();

                        var (_, details, stockError) = await inventoryService.ProcessItems(sale.Items, order.BranchId, order.SalesOrderId);
                        if (stockError != null)
                        {
                            await transaction.RollbackAsync();
                            return new TransactionImportResult { Errors = { $"Row {sale.Row}: {stockError}. Nothing was imported." } };
                        }

                        order.TotalAmount = sale.Total;
                        dbContext.SalesOrderDetails.AddRange(details);
                        dbContext.Payments.Add(new Payment
                        {
                            SalesOrderId = order.SalesOrderId,
                            PaymentMethod = sale.PaymentMethod,
                            ReferenceNumber = sale.ReferenceNumber,
                            AmountPaid = sale.Total,
                            ChangeAmount = 0,
                            DiscountName = sale.Discount?.DiscountName,
                            DiscountType = sale.Discount?.DiscountType,
                            DiscountAmount = sale.Discount?.DiscountAmount.ToString(),
                            DiscountPercent = sale.Discount?.DiscountPercent.ToString(),
                            PaymentDate = sale.TimestampUtc
                        });
                        await dbContext.SaveChangesAsync();
                        result.Created++;
                    }

                    dbContext.AuditLogs.Add(new AuditLogs
                    {
                        EmployeeDisplayId = claims.EmployeeDisplayId,
                        EmployeeName = claims.EmployeeName,
                        BranchLocation = claims.BranchLocation,
                        LogAction = $"Imported {result.Created} transaction(s), skipped {result.Skipped}",
                        LogModule = "TRANSACTIONS",
                        LogTimestamp = DateTime.UtcNow
                    });
                    await dbContext.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            }

            return result;
        }

        private static decimal ApplyDiscount(decimal subtotal, Discounts? discount)
        {
            if (discount == null) return subtotal;
            return string.Equals(discount.DiscountType, "PERCENTAGE", StringComparison.OrdinalIgnoreCase)
                ? Math.Max(0, subtotal * (1 - discount.DiscountPercent / 100))
                : Math.Max(0, subtotal - discount.DiscountAmount);
        }

        private static AccountProfiles? FindEmployee(List<AccountProfiles> employees, string label)
        {
            if (label == "") return null;

            var idMatch = EmployeeIdInLabel.Match(label);
            if (idMatch.Success)
            {
                var byId = employees.FirstOrDefault(e => string.Equals(e.EmployeeDisplayId, idMatch.Groups[1].Value.Trim(), StringComparison.OrdinalIgnoreCase));
                if (byId != null) return byId;
            }

            var namePart = idMatch.Success ? label[..idMatch.Index].Trim() : label;
            var parts = namePart.Split(',', 2);
            if (parts.Length != 2) return null;
            var matches = employees.Where(e =>
                string.Equals(e.LastName?.Trim(), parts[0].Trim(), StringComparison.OrdinalIgnoreCase) &&
                string.Equals(e.FirstName?.Trim(), parts[1].Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
            return matches.Count == 1 ? matches[0] : null;
        }
    }
}
