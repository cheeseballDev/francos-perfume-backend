using ClosedXML.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.TransactionDTOs;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionExportService
    {
        private readonly DatabaseContext dbContext;

        public TransactionExportService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        //add claims as a parameter at deployment
        public async Task<byte[]> GenerateTransactionPDF()
        {
            //var role = claims.Role;
            //var userBranchId = int.Parse(claims.BranchId);
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Payments)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
            .AsQueryable();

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
                SalesOrderId = i.SalesOrderDisplayId ?? "N/A",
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

            var document = new TransactionsDocument(data);
            return document.GeneratePdf();
        }

        public async Task<byte[]> GenerateTransactionXlsx()
        {
            //var role = claims.Role;
            //var userBranchId = int.Parse(claims.BranchId);
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Branch)
                .Include(i => i.Payments)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            //uncomment when deployed
            /*
            if (!role.Equals("admin", StringComparison.OrdinalIgnoreCase) && !role.Equals("owner", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(so => so.BranchId == userBranchId);
            }
            */

            var transactions = await query.ToListAsync();

            var data = transactions
             .SelectMany(order => order.Items.Select(item => new
             {
                 SalesOrderId = order.SalesOrderDisplayId,
                 ProcessedBy = $"{order.Employee.LastName}, {order.Employee.FirstName}",
                 EmployeeDisplayId = order.Employee.EmployeeDisplayId,
                 BranchLocation = order.Branch.BranchLocation,
                 Amount = order.TotalAmount,
                 PaymentMethod = order.Payments.FirstOrDefault()?.PaymentMethod,
                 DiscountName = order.Payments.FirstOrDefault()?.DiscountName,
                 ProductDisplayId = item.Products.ProductDisplayId,
                 ProductName = item.Products.ProductName,
                 Qty = item.Quantity,
                 TransactionDate = order.SalesTimestamp,
                 ImportTimestamp = order.ImportTimestamp
             }))
             .ToList();

            using (var package = new XLWorkbook())
            {
                var worksheet = package.Worksheets.Add("Transactions");

                worksheet.Cell("A1").Value = "Sales Order ID";
                worksheet.Cell("B1").Value = "Processed By";
                worksheet.Cell("C1").Value = "Employee Display ID";
                worksheet.Cell("D1").Value = "Branch Location";
                worksheet.Cell("E1").Value = "Amount";
                worksheet.Cell("F1").Value = "Payment Method";
                worksheet.Cell("G1").Value = "Discount Name";
                worksheet.Cell("H1").Value = "Product Display ID";
                worksheet.Cell("I1").Value = "Product Name";
                worksheet.Cell("J1").Value = "Quantity";
                worksheet.Cell("K1").Value = "Transaction Date";
                worksheet.Cell("L1").Value = "Import Timestamp";

                for (int i = 0; i < data.Count; i++)
                {
                    worksheet.Cell(i + 2, 1).Value = data[i].SalesOrderId;
                    worksheet.Cell(i + 2, 2).Value = data[i].ProcessedBy;
                    worksheet.Cell(i + 2, 3).Value = data[i].EmployeeDisplayId;
                    worksheet.Cell(i + 2, 4).Value = data[i].BranchLocation;
                    worksheet.Cell(i + 2, 5).Value = data[i].Amount;
                    worksheet.Cell(i + 2, 6).Value = data[i].PaymentMethod;
                    worksheet.Cell(i + 2, 7).Value = data[i].DiscountName;
                    worksheet.Cell(i + 2, 8).Value = data[i].ProductDisplayId;
                    worksheet.Cell(i + 2, 9).Value = data[i].ProductName;
                    worksheet.Cell(i + 2, 10).Value = data[i].Qty;
                    worksheet.Cell(i + 2, 11).Value = data[i].TransactionDate;
                    worksheet.Cell(i + 2, 12).Value = data[i].ImportTimestamp;
                }

                using var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return stream.ToArray();
            }
        }
    }
}
