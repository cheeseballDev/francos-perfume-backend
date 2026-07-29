using ClosedXML.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.TransactionDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionImportService
    {
        private readonly DatabaseContext dbContext;

        public TransactionImportService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task ImportTransactions(IFormFile file)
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
                List<TransactionImportDTO> rows = new();
                for (int row = 2; row <= lastRow; row++)
                {
                    rows.Add(new TransactionImportDTO
                    {
                        ProcessedBy = worksheet.Cell(row, 2).GetString(),
                        EmployeeDisplayId = worksheet.Cell(row, 3).GetString(),
                        BranchLocation = worksheet.Cell(row, 4).GetString(),
                        Amount = (decimal)worksheet.Cell(row, 5).GetDouble(),
                        PaymentMethod = worksheet.Cell(row, 6).GetString(),
                        DiscountName = worksheet.Cell(row, 7).GetString(),
                        ProductDisplayId = worksheet.Cell(row, 8).GetString(),
                        ProductName = worksheet.Cell(row, 9).GetString(),
                        Qty = worksheet.Cell(row, 10).GetValue<int>(),
                        TransactionDate = DateTime.SpecifyKind(worksheet.Cell(row, 11).GetDateTime(),DateTimeKind.Utc),
                        ImportTimestamp = worksheet.Cell(row, 12).TryGetValue<DateTime>(out var dt) ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : DateTime.UtcNow
                    });
                }

                var groups = rows.GroupBy(x => new
                {
                    x.EmployeeDisplayId,
                    x.BranchLocation,
                    x.TransactionDate,
                    x.PaymentMethod,
                    x.DiscountName,
                    x.Amount
                });

                var employees = await dbContext.EmployeeProfiles
                    .ToDictionaryAsync(e => e.EmployeeDisplayId);

                var branches = await dbContext.Branches
                    .ToDictionaryAsync(b => b.BranchLocation);

                var products = await dbContext.Products
                    .ToDictionaryAsync(p => p.ProductDisplayId);

                foreach (var group in groups)
                {
                    var first = group.First();

                    var salesOrder = new SalesOrder
                    {
                        EmployeeId = employees[first.EmployeeDisplayId].EmployeeId,
                        BranchId = branches[first.BranchLocation].BranchId,
                        SalesTimestamp = DateTime.SpecifyKind(first.TransactionDate, DateTimeKind.Utc),
                        ImportTimestamp = first.ImportTimestamp.HasValue? DateTime.SpecifyKind(first.ImportTimestamp.Value, DateTimeKind.Utc) : DateTime.UtcNow,
                        TotalAmount = first.Amount
                    };

                    dbContext.SalesOrders.Add(salesOrder);

                    await dbContext.SaveChangesAsync();

                    var payment = new Payment
                    {
                        SalesOrderId = salesOrder.SalesOrderId,
                        PaymentMethod = first.PaymentMethod,
                        DiscountName = first.DiscountName
                    };

                    dbContext.Payments.Add(payment);


                    foreach (var row in group)
                    {
                        var item = new SalesOrderDetail
                        {
                            SalesOrderId = salesOrder.SalesOrderId,
                            ProductId = products[row.ProductDisplayId].ProductId,
                            Quantity = row.Qty
                        };

                        dbContext.SalesOrderDetails.Add(item);
                    }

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