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
            //var role = claims.Role;
            //var userBranchId = int.Parse(claims.BranchId);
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
            }

            query = query.OrderByDescending(so => so.SalesTimestamp);

            //uncomment when deployed
            /*
            if (!role.Equals("admin", StringComparison.OrdinalIgnoreCase) && !role.Equals("owner", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(so => so.BranchId == userBranchId);
            }
            */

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
            //var role = claims.Role;
            //var userBranchId = int.Parse(claims.BranchId);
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
            }

            query = query.OrderByDescending(so => so.SalesTimestamp);

            //uncomment when deployed
            /*
            if (!role.Equals("admin", StringComparison.OrdinalIgnoreCase) && !role.Equals("owner", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(so => so.BranchId == userBranchId);
            }
            */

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
                    worksheet.Cell(i + 2, 7).Value = data[i].TransactionDate.ToString("yyyy-MM-dd HH:mm:ss");
                }

                using var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return stream.ToArray();
            }
        }
    }
}