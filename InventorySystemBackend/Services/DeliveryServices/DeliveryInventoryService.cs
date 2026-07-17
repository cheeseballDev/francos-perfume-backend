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
            var productIds = items.Select(i => i.ProductId).ToList();

            var inventories = await dbContext.Inventories
                .Where(i =>
                    i.BranchId == fromBranchId &&
                    productIds.Contains(i.ProductId))
                .ToDictionaryAsync(i => i.ProductId);

            var batchItems = await dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b =>
                    productIds.Contains(b.ProductId) &&
                    b.InventoryBatch.BranchId == fromBranchId &&
                    b.Quantity > 0)
                .OrderBy(b => b.InventoryBatch.ExpiryDate)
                .ThenBy(b => b.CreatedAt)
                .ToListAsync();

            var grouped = batchItems
                .GroupBy(b => b.ProductId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var item in items)
            {
                if (!inventories.ContainsKey(item.ProductId))
                    return "Item not in source inventory";

                var inventory = inventories[item.ProductId];

                var productBatches = grouped.GetValueOrDefault(item.ProductId);

                if (productBatches == null || !productBatches.Any())
                    return "Item not in batch inventory";

                var totalBatchQty = productBatches.Sum(b => b.Quantity);

                if (totalBatchQty < item.Quantity)
                    return "Insufficient batch stock";

                var remainingQty = item.Quantity;

                foreach (var batch in productBatches)
                {
                    if (remainingQty <= 0)
                        break;

                    int qtyTaken;

                    if (batch.Quantity <= remainingQty)
                    {
                        qtyTaken = batch.Quantity;
                        remainingQty -= batch.Quantity;
                        batch.Quantity = 0;
                    }
                    else
                    {
                        qtyTaken = remainingQty;
                        batch.Quantity -= remainingQty;
                        remainingQty = 0;
                    }

                    dbContext.DeliveryBatchItems.Add(
                        new DeliveryBatchItems
                        {
                            DeliveryItemId = item.DeliveryitemId,
                            BatchItemId = batch.BatchItemId,
                            Quantity = qtyTaken
                        });
                }
            }
            return null;
        }
    }
}