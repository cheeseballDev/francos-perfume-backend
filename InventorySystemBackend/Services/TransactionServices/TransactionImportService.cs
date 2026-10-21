using ClosedXML.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionImportService
    {
        private readonly DatabaseContext dbContext;

        public TransactionImportService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task ImportTransactions(IFormFile file, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                using var stream = new MemoryStream();
                await file.CopyToAsync(stream);
                stream.Position = 0;
                using var workbook = new XLWorkbook(stream);
                var worksheet = workbook.Worksheets.First();
                int lastRow = worksheet.LastRowUsed().RowNumber();

                var employees = await dbContext.EmployeeProfiles.ToListAsync();
                var products = await dbContext.Products.ToListAsync();

                for (int row = 2; row <= lastRow; row++)
                {
                    if (worksheet.Cell(row, 1).IsEmpty()) continue;

                    string processedBy = worksheet.Cell(row, 2).GetString()?.Trim() ?? string.Empty;
                    decimal amount = 0;
                    if (!worksheet.Cell(row, 3).IsEmpty())
                    {
                        try { amount = (decimal)worksheet.Cell(row, 3).GetDouble(); } catch { }
                    }

                    string paymentMethod = worksheet.Cell(row, 4).GetString()?.Trim();
                    if (string.IsNullOrEmpty(paymentMethod)) paymentMethod = "CASH";

                    string discountName = worksheet.Cell(row, 5).GetString()?.Trim();
                    if (string.Equals(discountName, "N/A", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(discountName))
                        discountName = null;

                    string productListStr = worksheet.Cell(row, 6).GetString() ?? string.Empty;

                    DateTime transactionDate = DateTime.UtcNow;
                    var dateCell = worksheet.Cell(row, 7);
                    if (!dateCell.IsEmpty())
                    {
                        if (dateCell.TryGetValue<DateTime>(out var parsedDate))
                        {
                            transactionDate = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc);
                        }
                        else
                        {
                            string dateStr = dateCell.GetString();
                            if (DateTime.TryParse(dateStr, out var parsedStrDate))
                            {
                                transactionDate = DateTime.SpecifyKind(parsedStrDate, DateTimeKind.Utc);
                            }
                        }
                    }

                    int? employeeId = null;
                    if (!string.IsNullOrEmpty(processedBy) && processedBy != ",")
                    {
                        var parts = processedBy.Split(new[] { ',' }, 2);
                        if (parts.Length == 2)
                        {
                            string lastName = parts[0].Trim();
                            string firstName = parts[1].Trim();
                            var emp = employees.FirstOrDefault(e =>
                                string.Equals(e.LastName, lastName, StringComparison.OrdinalIgnoreCase) &&
                                string.Equals(e.FirstName, firstName, StringComparison.OrdinalIgnoreCase));
                            if (emp != null)
                            {
                                employeeId = emp.EmployeeId;
                            }
                        }
                    }

                    if (!employeeId.HasValue && employees.Any())
                    {
                        employeeId = employees.First().EmployeeId;
                    }

                    var salesOrder = new SalesOrder
                    {
                        SalesTimestamp = transactionDate,
                        ImportTimestamp = DateTime.UtcNow,
                        TotalAmount = amount,
                        EmployeeId = employeeId.Value
                    };

                    dbContext.SalesOrders.Add(salesOrder);
                    await dbContext.SaveChangesAsync();

                    var payment = new Payment
                    {
                        SalesOrderId = salesOrder.SalesOrderId,
                        PaymentMethod = paymentMethod,
                        DiscountName = discountName
                    };
                    dbContext.Payments.Add(payment);

                    if (!string.IsNullOrEmpty(productListStr))
                    {
                        var itemEntries = productListStr.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        foreach (var entry in itemEntries)
                        {
                            var match = Regex.Match(entry.Trim(), @"^(.+?)\s*\((?:Qty:\s*|x)(\d+)\)$", RegexOptions.IgnoreCase);
                            if (match.Success)
                            {
                                string productName = match.Groups[1].Value.Trim();
                                int qty = int.Parse(match.Groups[2].Value);

                                var prod = products.FirstOrDefault(p => string.Equals(p.ProductName, productName, StringComparison.OrdinalIgnoreCase));
                                if (prod != null)
                                {
                                    var orderDetail = new SalesOrderDetail
                                    {
                                        SalesOrderId = salesOrder.SalesOrderId,
                                        ProductId = prod.ProductId,
                                        Quantity = qty
                                    };
                                    dbContext.SalesOrderDetails.Add(orderDetail);
                                }
                            }
                        }
                    }

                    dbContext.AuditLogs.Add(new AuditLogs
                    {
                        EmployeeDisplayId = claims.EmployeeDisplayId,
                        EmployeeName = claims.EmployeeName,
                        BranchLocation = claims.BranchLocation,
                        LogAction = "Imported transactions",
                        LogModule = "TRANSACTIONS",
                        LogTimestamp = DateTime.UtcNow
                    });

                    await dbContext.SaveChangesAsync();
                }

                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}