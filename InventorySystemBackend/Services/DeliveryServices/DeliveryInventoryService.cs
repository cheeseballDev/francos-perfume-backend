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

            var batchItems = await dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b =>
                    productIds.Contains(b.product_id) &&
                    b.InventoryBatch.branch_id == fromBranchId &&
                    b.quantity > 0)
                .OrderBy(b => b.InventoryBatch.expiry_date)
                .ThenBy(b => b.created_at)
                .ToListAsync();

            var grouped = batchItems
                .GroupBy(b => b.product_id)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var item in items)
            {
                if (!inventories.ContainsKey(item.product_id))
                    return "Item not in source inventory";

                var inventory = inventories[item.product_id];

                var productBatches = grouped.GetValueOrDefault(item.product_id);

                if (productBatches == null || !productBatches.Any())
                    return "Item not in batch inventory";

                var totalBatchQty = productBatches.Sum(b => b.quantity);

                if (totalBatchQty < item.quantity)
                    return "Insufficient batch stock";

                var remainingQty = item.quantity;

                foreach (var batch in productBatches)
                {
                    if (remainingQty <= 0)
                        break;

                    int qtyTaken;

                    if (batch.quantity <= remainingQty)
                    {
                        qtyTaken = batch.quantity;
                        remainingQty -= batch.quantity;
                        batch.quantity = 0;
                    }
                    else
                    {
                        qtyTaken = remainingQty;
                        batch.quantity -= remainingQty;
                        remainingQty = 0;
                    }

                    dbContext.DeliveryBatchItems.Add(
                        new DeliveryBatchItems
                        {
                            delivery_item_id = item.delivery_item_id,
                            batch_item_id = batch.batch_item_id,
                            quantity = qtyTaken
                        });
                }
            }
            return null;
        }
    }
}