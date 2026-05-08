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
            var productIds = items.Select(i => i.product_id).ToList();

            var products = await dbContext.Products
                .Where(p => productIds.Contains(p.product_id))
                .ToDictionaryAsync(p => p.product_id);

            var inventories = await dbContext.Inventories
                .Where(i => productIds.Contains(i.product_id) && i.branch_id == branchId)
                .ToDictionaryAsync(i => i.product_id);

            decimal total = 0;
            var details = new List<SalesOrderDetail>();

            foreach (var item in items)
            {
                if (!products.ContainsKey(item.product_id))
                    return (0, null, "Product does not exist");

                if (!inventories.ContainsKey(item.product_id))
                    return (0, null, "Item not in inventory");

                var product = products[item.product_id];
                var inventory = inventories[item.product_id];

                if (inventory.product_qty < item.quantity)
                    return (0, null, "Insufficient stock");

                inventory.product_qty -= item.quantity;

                var remainingQty = item.quantity;

                var batchItems = await dbContext.InventoryBatchItems
                    .Include(b => b.InventoryBatch)
                    .Where(b =>
                        b.product_id == item.product_id &&
                        b.InventoryBatch.branch_id == branchId &&
                        b.quantity > 0)
                    .OrderBy(b => b.expiry_date)
                    .ThenBy(b => b.created_at)
                    .ToListAsync();

                var totalBatchQty = batchItems.Sum(b => b.quantity);

                if (totalBatchQty < item.quantity)
                    return (0, null, "Insufficient batch stock");

                foreach (var batch in batchItems)
                {
                    if (remainingQty <= 0)
                        break;

                    if (batch.quantity <= remainingQty)
                    {
                        remainingQty -= batch.quantity;
                        batch.quantity = 0;
                    }
                    else
                    {
                        batch.quantity -= remainingQty;
                        remainingQty = 0;
                    }
                }

                details.Add(new SalesOrderDetail
                {
                    sales_order_id = orderId,
                    product_id = item.product_id,
                    quantity = item.quantity,
                    unit_price = product.product_price
                });
            }

            return (total, details, null);
        }
    }
}
