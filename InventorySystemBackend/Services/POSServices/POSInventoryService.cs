using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class POSInventoryService
    {
        private readonly DatabaseContext dbContext;

        public POSInventoryService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<(decimal, List<SalesOrderDetail>, string?)> ProcessItems(List<SalesOrderItemDTO> items, int branchId, int orderId)
        {
            var productIds = items.Select(i => i.ProductId).ToList();

            var products = await dbContext.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId);

            var inventories = await dbContext.Inventories
                .Where(i => productIds.Contains(i.ProductId) && i.BranchId == branchId)
                .ToDictionaryAsync(i => i.ProductId);
            

            decimal total = 0;
            var details = new List<SalesOrderDetail>();

            foreach (var item in items)
            {
                if (item.Quantity <= 0)
                    return (0, new List<SalesOrderDetail>(), "Item quantity must be greater than zero.");

                if (!products.ContainsKey(item.ProductId))
                    return (0, new List<SalesOrderDetail>(), "Product does not exist");

                if (!inventories.ContainsKey(item.ProductId))
                    return (0, new List<SalesOrderDetail>(), "Item not in inventory");

                if (string.Equals(products[item.ProductId].ProductStatus, "ARCHIVED", StringComparison.OrdinalIgnoreCase))
                    return (0, new List<SalesOrderDetail>() ,$"Product '{products[item.ProductId].ProductName}' is archived.");


                var product = products[item.ProductId];
                var inventory = inventories[item.ProductId];

                var remainingQty = item.Quantity;

                var batchItems = await dbContext.InventoryBatchItems
                    .Include(b => b.InventoryBatch)
                    .Where(b =>
                        b.ProductId == item.ProductId &&
                        b.InventoryBatch.BranchId == branchId &&
                        b.Quantity > 0)
                    .OrderBy(b => b.CreatedAt)
                    .ToListAsync();

                var totalBatchQty = batchItems.Sum(b => b.Quantity);

                if (totalBatchQty < item.Quantity)
                    return (0, new List<SalesOrderDetail>(), "Insufficient batch stock");

                foreach (var batch in batchItems)
                {
                    if (remainingQty <= 0)
                        break;

                    if (batch.Quantity <= remainingQty)
                    {
                        remainingQty -= batch.Quantity;
                        batch.Quantity = 0;
                    }
                    else
                    {
                        batch.Quantity -= remainingQty;
                        remainingQty = 0;
                    }
                }

              
                total += (product.ProductPrice * item.Quantity);

                details.Add(new SalesOrderDetail
                {
                    SalesOrderId = orderId,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = product.ProductPrice
                });
            }

            return (total, details, null);
        }
    }
}