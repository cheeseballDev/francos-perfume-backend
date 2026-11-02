using ClosedXML.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.TransactionDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System.Security.Claims;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionExportService
    {
        private readonly DatabaseContext dbContext;

        public TransactionExportService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<byte[]> GenerateTransactionPDF(ClaimsGetter claims, TransactionFilterDTO? filter = null)
        {
            var role = claims.Role;
            var userBranchId = int.Parse(claims.BranchId);
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Payments)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            if (filter != null)
            {
                if (filter.FromDate.HasValue)
                {
                    var cleanFromDate = filter.FromDate.Value.Date;
                    var fromDate = FilipinoTime.StartOfDayUtc(cleanFromDate);
                    query = query.Where(i => i.SalesTimestamp >= fromDate);
                }

                if (filter.ToDate.HasValue)
                {
                    var cleanToDate = filter.ToDate.Value.Date;
                    var toDate = FilipinoTime.EndOfDayUtc(cleanToDate);
                    query = query.Where(i => i.SalesTimestamp <= toDate);
                }

                if (!string.IsNullOrEmpty(filter.PaymentMethods)){
                    query = query.Where(i => i.Payments.Any(p => p.PaymentMethod == filter.PaymentMethods));
                }

                if (filter.Employees?.Any() == true)
                {
                    query = query.Where(i => filter.Employees.Contains(String.Concat(i.Employee.LastName, ", ", i.Employee.FirstName)));
                }
            }

            query = query.OrderByDescending(so => so.SalesTimestamp);

            if (!role.Equals("admin", StringComparison.OrdinalIgnoreCase) && !role.Equals("owner", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(so => so.BranchId == userBranchId);
            }

            var transactions = await query.ToListAsync();

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                SalesOrderId = i.SalesOrderId,
                SalesOrderDisplayId = i.SalesOrderDisplayId ?? "N/A",
                ProcessedBy = String.Concat(i.Employee.LastName, ", ", i.Employee.FirstName) ?? "Unknown",
                TransactionDate = i.SalesTimestamp,
                Amount = i.TotalAmount,
                PaymentMethod = i.Payments.FirstOrDefault()?.PaymentMethod ?? "N/A",
                DiscountName = i.Payments.FirstOrDefault()?.DiscountName ?? "N/A",
                ProductList = i.Items.Select(item => new TransactionItemDTO
                {
                    ProductName = item.Products?.ProductName ?? "Unknown",
                    Qty = item.Quantity
                }).ToList()
            }).ToList();

            dbContext.AuditLogs.Add(new AuditLogs
            {
                EmployeeDisplayId = claims.EmployeeDisplayId,
                EmployeeName = claims.EmployeeName,
                BranchLocation = claims.BranchLocation,
                LogAction = $"Exported transaction",
                LogModule = "TRANSACTIONS",
                LogTimestamp = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();

            var document = new TransactionsDocument(data);
            return document.GeneratePdf();
        }

        public async Task<byte[]> GenerateTransactionXlsx(ClaimsGetter claims, TransactionFilterDTO? filter = null)
        {
            var role = claims.Role;
            var userBranchId = int.Parse(claims.BranchId);
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Payments)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            if (filter != null)
            {
                if (filter.FromDate.HasValue)
                {
                    var cleanFromDate = filter.FromDate.Value.Date;
                    var fromDate = FilipinoTime.StartOfDayUtc(cleanFromDate);
                    query = query.Where(i => i.SalesTimestamp >= fromDate);
                }

                if (filter.ToDate.HasValue)
                {
                    var cleanToDate = filter.ToDate.Value.Date;
                    var toDate = FilipinoTime.EndOfDayUtc(cleanToDate);
                    query = query.Where(i => i.SalesTimestamp <= toDate);
                }

                if (!string.IsNullOrEmpty(filter.PaymentMethods))
                {
                    query = query.Where(i => i.Payments.Any(p => p.PaymentMethod == filter.PaymentMethods));
                }
            }

            query = query.OrderByDescending(so => so.SalesTimestamp);

            if (!role.Equals("admin", StringComparison.OrdinalIgnoreCase) && !role.Equals("owner", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(so => so.BranchId == userBranchId);
            }

            var transactions = await query.ToListAsync();

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                SalesOrderId = i.SalesOrderId,
                SalesOrderDisplayId = i.SalesOrderDisplayId ?? "N/A",
                ProcessedBy = String.Concat(i.Employee.LastName, ", ", i.Employee.FirstName) ?? "Unknown",
                TransactionDate = i.SalesTimestamp,
                Amount = i.TotalAmount,
                PaymentMethod = i.Payments.FirstOrDefault()?.PaymentMethod ?? "N/A",
                DiscountName = i.Payments.FirstOrDefault()?.DiscountName ?? "N/A",
                ProductList = i.Items.Select(item => new TransactionItemDTO
                {
                    ProductName = item.Products?.ProductName ?? "Unknown",
                    Qty = item.Quantity
                }).ToList()
            }).ToList();

            dbContext.AuditLogs.Add(new AuditLogs
            {
                EmployeeDisplayId = claims.EmployeeDisplayId,
                EmployeeName = claims.EmployeeName,
                BranchLocation = claims.BranchLocation,
                LogAction = $"Exported transaction",
                LogModule = "TRANSACTIONS",
                LogTimestamp = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();

            using (var package = new XLWorkbook())
            {
                var worksheet = package.Worksheets.Add("Transactions");

                worksheet.Cells("A1").Value = "Sales Order ID";
                worksheet.Cells("B1").Value = "Processed By";
                worksheet.Cells("C1").Value = "Amount";
                worksheet.Cells("D1").Value = "Payment Method";
                worksheet.Cells("E1").Value = "Discount Name";
                worksheet.Cells("F1").Value = "Product List";
                worksheet.Cells("G1").Value = "Transaction Date";

                for (int i = 0; i < data.Count; i++)
                {
                    worksheet.Cell(i + 2, 1).Value = data[i].SalesOrderId;
                    worksheet.Cell(i + 2, 2).Value = data[i].ProcessedBy;
                    worksheet.Cell(i + 2, 3).Value = data[i].Amount;
                    worksheet.Cell(i + 2, 4).Value = data[i].PaymentMethod;
                    worksheet.Cell(i + 2, 5).Value = data[i].DiscountName;
                    worksheet.Cell(i + 2, 6).Value = string.Join(", ", data[i].ProductList.Select(p => $"{p.ProductName} (Qty: {p.Qty})"));
                    worksheet.Cell(i + 2, 7).Value = FilipinoTime.ToPh(data[i].TransactionDate).ToString("yyyy-MM-dd HH:mm:ss");
                }

                using var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return stream.ToArray();
            }
        }

        public async Task<byte[]> GenerateTop10TransactionXlsx(ClaimsGetter claims, BranchTransactionQuery dto)
        {
            var salesQuery = dbContext.SalesOrderDetails
                .Include(item => item.Sales)
                .Include(item => item.Products)
                .AsQueryable();

            if (claims.Role.ToUpper() != "OWNER")
            {
                salesQuery = salesQuery.Where(item => item.Sales.BranchId == Convert.ToInt32(claims.BranchId));
            }
            else if (dto.BranchIds != null && dto.BranchIds.Any())
            {
                salesQuery = salesQuery.Where(item => dto.BranchIds.Contains(item.Sales.BranchId));
            }

            if (dto.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(dto.FromDate.Value);
                salesQuery = salesQuery.Where(item => item.Sales.SalesTimestamp >= fromDate);
            }
            if (dto.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(dto.ToDate.Value);
                salesQuery = salesQuery.Where(item => item.Sales.SalesTimestamp <= toDate);
            }

            var productStats = await salesQuery
                .Where(item => item.Products != null)
                .GroupBy(item => new { item.ProductId, item.Products.ProductName })
                .Select(g => new ProductPerformanceDTO
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductName ?? "Unknown",
                    TotalUnitsSold = g.Sum(item => item.Quantity),
                    TotalRevenue = g.Sum(item => item.Quantity * item.UnitPrice)
                })
                .ToListAsync();

            var report = new SalesReportDTO
            {
                FromDate = dto.FromDate ?? DateTime.MinValue,
                ToDate = dto.ToDate ?? DateTime.MaxValue,
                TotalRevenue = productStats.Sum(x => x.TotalRevenue),
                Top10ByUnits = productStats.OrderByDescending(x => x.TotalUnitsSold).Take(10).ToList(),
                Bottom10ByUnits = productStats.OrderBy(x => x.TotalUnitsSold).Take(10).ToList(),
                Top10ByRevenue = productStats.OrderByDescending(x => x.TotalRevenue).Take(10).ToList(),
                Bottom10ByRevenue = productStats.OrderBy(x => x.TotalRevenue).Take(10).ToList()
            };

            using (var package = new XLWorkbook())
            {
                var summarySheet = package.Worksheets.Add("Summary");
                summarySheet.Cell("A1").Value = "Period";
                summarySheet.Cell("B1").Value = (dto.FromDate, dto.ToDate) switch
                {
                    (null, null) => "All time",
                    (DateTime from, null) => $"From {from:yyyy-MM-dd}",
                    (null, DateTime to) => $"Up to {to:yyyy-MM-dd}",
                    (DateTime from, DateTime to) => $"{from:yyyy-MM-dd} to {to:yyyy-MM-dd}",
                };
                summarySheet.Cell("A2").Value = "Total Revenue";
                summarySheet.Cell("B2").Value = report.TotalRevenue;

                summarySheet.Cell("B2").Style.NumberFormat.Format = "#,##0.00";
                summarySheet.Range("A1:A2").Style.Font.Bold = true;

                void PopulateRankingSheet(string sheetName, List<ProductPerformanceDTO> items)
                {
                    var sheet = package.Worksheets.Add(sheetName);
                    sheet.Cell("A1").Value = "Product ID";
                    sheet.Cell("B1").Value = "Product Name";
                    sheet.Cell("C1").Value = "Total Units Sold";
                    sheet.Cell("D1").Value = "Total Revenue";

                    if (items != null)
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            var item = items[i];
                            int row = i + 2;

                            sheet.Cell(row, 1).Value = item.ProductId;
                            sheet.Cell(row, 2).Value = item.ProductName;
                            sheet.Cell(row, 3).Value = item.TotalUnitsSold;
                            sheet.Cell(row, 4).Value = item.TotalRevenue;
                        }
                    }
                }

                PopulateRankingSheet("Top 10 Units", report.Top10ByUnits);
                PopulateRankingSheet("Bottom 10 Units", report.Bottom10ByUnits);
                PopulateRankingSheet("Top 10 Revenue", report.Top10ByRevenue);
                PopulateRankingSheet("Bottom 10 Revenue", report.Bottom10ByRevenue);

                foreach (var sheet in package.Worksheets)
                {
                    var header = sheet.Row(1);
                    header.Style.Font.Bold = true;
                    header.Style.Fill.BackgroundColor = XLColor.LightBlue;

                    sheet.Columns().AdjustToContents();
                    sheet.SheetView.FreezeRows(1);
                    sheet.RangeUsed()?.SetAutoFilter();
                }

                foreach (var sheetName in new[] { "Top 10 Units", "Bottom 10 Units", "Top 10 Revenue", "Bottom 10 Revenue" })
                {
                    package.Worksheet(sheetName).Column(4).Style.NumberFormat.Format = "#,##0.00";
                }

                using var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return stream.ToArray();
            }
        }
    }
}