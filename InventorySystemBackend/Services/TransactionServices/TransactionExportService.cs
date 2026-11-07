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
                .AsNoTracking()
                .Include(i => i.Employee)
                .Include(i => i.Payments)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            query = ApplyExportFilters(query, claims, filter);

            var transactions = await query
                .OrderByDescending(so => so.SalesTimestamp)
                .ToListAsync();

            if (role.Equals("staff", StringComparison.OrdinalIgnoreCase))
            {
                var todayStart = FilipinoTime.StartOfDayUtc(FilipinoTime.NowPh);
                var todayEnd = FilipinoTime.EndOfDayUtc(FilipinoTime.NowPh);
                query = query.Where(so => so.SalesTimestamp >= todayStart && so.SalesTimestamp <= todayEnd);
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
            var query = dbContext.SalesOrders
                .AsNoTracking()
                .Include(i => i.Employee)
                .Include(i => i.Payments)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            query = ApplyExportFilters(query, claims, filter);

            var transactions = await query
                .OrderByDescending(so => so.SalesTimestamp)
                .ToListAsync();

                if (!string.IsNullOrEmpty(filter.PaymentMethods))
                {
                    query = query.Where(i => i.Payments.Any(p => p.PaymentMethod == filter.PaymentMethods));
                }
            }

            if (!TransactionWorkbook.CanSeeAllBranches(claims) && int.TryParse(claims.BranchId, out var userBranchId))
            {
                query = query.Where(so => so.BranchId == userBranchId);
            }

            if (string.Equals(claims.Role, "staff", StringComparison.OrdinalIgnoreCase))
            {
                var todayStart = FilipinoTime.StartOfDayUtc(FilipinoTime.NowPh);
                var todayEnd = FilipinoTime.EndOfDayUtc(FilipinoTime.NowPh);
                query = query.Where(so => so.SalesTimestamp >= todayStart && so.SalesTimestamp <= todayEnd);
            }

            var transactions = await query.OrderByDescending(so => so.SalesTimestamp).ToListAsync();

            var rows = transactions.Select(i =>
            {
                var payment = i.Payments.FirstOrDefault();
                return new TransactionSheetRow
                {
                    SalesOrderId = i.SalesOrderDisplayId ?? i.SalesOrderId.ToString(),
                    ProcessedBy = i.Employee == null ? "" : TransactionWorkbook.EmployeeLabel(i.Employee.LastName, i.Employee.FirstName, i.Employee.EmployeeDisplayId),
                    Amount = i.TotalAmount,
                    PaymentMethod = payment?.PaymentMethod ?? "",
                    DiscountName = payment?.DiscountName ?? "",
                    ProductList = string.Join(", ", i.Items.Select(item => $"{item.Products?.ProductName ?? "Unknown"} (Qty: {item.Quantity})")),
                    TransactionDatePh = FilipinoTime.ToPh(i.SalesTimestamp),
                    ReferenceNumber = payment?.ReferenceNumber ?? ""
                };
            }).ToList();

            dbContext.AuditLogs.Add(new AuditLogs
            {
                EmployeeDisplayId = claims.EmployeeDisplayId,
                EmployeeName = claims.EmployeeName,
                BranchLocation = claims.BranchLocation,
                LogAction = "Exported transaction",
                LogModule = "TRANSACTIONS",
                LogTimestamp = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();

            var lists = await TransactionWorkbook.LoadListsAsync(dbContext, claims);
            return TransactionWorkbook.Build(rows, lists);
        }

        public async Task<byte[]> GenerateImportTemplate(ClaimsGetter claims)
        {
            var lists = await TransactionWorkbook.LoadListsAsync(dbContext, claims);
            return TransactionWorkbook.Build(new List<TransactionSheetRow>(), lists);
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

        private IQueryable<SalesOrder> ApplyExportFilters(IQueryable<SalesOrder> query, ClaimsGetter claims, TransactionFilterDTO? filter)
        {
            var role = (claims.Role ?? string.Empty).ToUpper();
            if (role != "OWNER" && role != "ADMIN")
            {
                var userBranchId = Convert.ToInt32(claims.BranchId);
                query = query.Where(so => so.BranchId == userBranchId);
            }

            if (filter == null)
                return query;

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value.Date);
                query = query.Where(i => i.SalesTimestamp >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value.Date);
                query = query.Where(i => i.SalesTimestamp <= toDate);
            }

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i => EF.Functions.ILike(i.SalesOrderDisplayId, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrEmpty(filter.Branches))
            {
                query = query.Where(i => dbContext.Branches
                    .Where(b => b.BranchLocation == filter.Branches)
                    .Select(b => b.BranchId)
                    .Contains(i.BranchId));
            }

            if (!string.IsNullOrEmpty(filter.PaymentMethods))
            {
                query = query.Where(i => dbContext.Payments
                    .Where(p => p.SalesOrderId == i.SalesOrderId)
                    .Select(p => p.PaymentMethod)
                    .Contains(filter.PaymentMethods));
            }

            if (!string.IsNullOrEmpty(filter.Discounts))
            {
                query = query.Where(i => dbContext.Payments
                    .Where(p => p.SalesOrderId == i.SalesOrderId)
                    .Select(p => p.DiscountName)
                    .Contains(filter.Discounts));
            }

            if (!string.IsNullOrEmpty(filter.Products))
            {
                query = query.Where(i => i.Items.Any(item => item.Products != null && item.Products.ProductName == filter.Products));
            }

            if (filter.Employees?.Any() == true)
            {
                query = query.Where(i => filter.Employees.Contains(String.Concat(i.Employee.LastName, ", ", i.Employee.FirstName)));
            }

            if (!string.IsNullOrEmpty(filter.TransactionTypes))
            {
                var type = filter.TransactionTypes.Trim().ToUpper();
                if (type == "REPLACED")
                    query = query.Where(i => dbContext.ProductReplacements.Any(r => r.SalesOrderId == i.SalesOrderId));
                else if (type == "NOT REPLACED")
                    query = query.Where(i => i.ReplacementsSalesOrderId == null && !dbContext.ProductReplacements.Any(r => r.SalesOrderId == i.SalesOrderId));
                else if (type == "UPGRADE PAYMENT")
                    query = query.Where(i => i.ReplacementsSalesOrderId != null);
            }

            return query;
        }
    }
}

