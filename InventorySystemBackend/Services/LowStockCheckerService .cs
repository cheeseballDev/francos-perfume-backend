using InventorySystemBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class LowStockCheckerService : BackgroundService
    {
        private readonly IServiceProvider serviceProvider;
        private const int LOW_STOCK_THRESHOLD = 20;

        public LowStockCheckerService(IServiceProvider serviceProvider)
        {
            this.serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await CheckLowStock();
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }

        private async Task CheckLowStock()
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

            var lowStockItems = await dbContext.InventoryBatchItems
                .GroupBy(b => new { b.ProductId, b.InventoryBatch.BranchId })
                .Select(g => new
                {
                    g.Key.ProductId,
                    g.Key.BranchId,
                    TotalQty = g.Sum(x => x.Quantity)
                })
                .Where(x => x.TotalQty <= LOW_STOCK_THRESHOLD && x.TotalQty > 0)
                .ToListAsync();

            foreach (var item in lowStockItems)
            {
                var product = await dbContext.Products
                    .FirstOrDefaultAsync(p => p.ProductId == item.ProductId);

                var alreadyNotified = await dbContext.Notifications
                    .AnyAsync(n =>
                        n.ReferenceId == item.ProductId.ToString() &&
                        n.Type == "LOW_STOCK" &&
                        n.CreatedAt >= DateTime.UtcNow.Date);

                if (!alreadyNotified && product != null)
                {
                    await notificationService.NotifyBranch(
                        item.BranchId,
                        "Low Stock Alert",
                        $"{product.ProductName} has only {item.TotalQty} units left.",
                        "LOW_STOCK",
                        item.ProductId.ToString()
                    );
                }
            }
        }
    }
}
