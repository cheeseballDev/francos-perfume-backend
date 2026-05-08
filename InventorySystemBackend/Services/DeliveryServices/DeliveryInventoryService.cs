using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class DeliveryInventoryService
    {
        private readonly DatabaseContext dbContext;

        public DeliveryInventoryService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<string?> ProcessDeliveryItems(
            List<DeliveryItems> items,
            int fromBranchId)
        {
            var productIds = items.Select(i => i.product_id).ToList();

            var inventories = await dbContext.Inventories
                .Where(i =>
                    i.branch_id == fromBranchId &&
                    productIds.Contains(i.product_id))
                .ToDictionaryAsync(i => i.product_id);

            foreach (var item in items)
            {
                if (!inventories.ContainsKey(item.product_id))
                    return "Item not in source inventory";

                var inventory = inventories[item.product_id];

                if (inventory.product_qty < item.quantity)
                    return "Insufficient stock in source branch";

                inventory.product_qty -= item.quantity;

                var remainingQty = item.quantity;

                var batchItems = await dbContext.InventoryBatchItems
                    .Include(b => b.InventoryBatch)
                    .Where(b =>
                        b.product_id == item.product_id &&
                        b.InventoryBatch.branch_id == fromBranchId &&
                        b.quantity > 0)
                    .OrderBy(b => b.expiry_date)
                    .ThenBy(b => b.created_at)
                    .ToListAsync();

                var totalBatchQty = batchItems.Sum(b => b.quantity);

                if (totalBatchQty < item.quantity)
                    return "Insufficient batch stock";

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
            }

            return null;
        }
    }
}