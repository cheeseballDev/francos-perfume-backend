using InventorySystemBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class DataRetentionBackgroundService : BackgroundService
    {
        private readonly IServiceProvider serviceProvider;
        private readonly ILogger<DataRetentionBackgroundService> logger;

        public DataRetentionBackgroundService(IServiceProvider serviceProvider, ILogger<DataRetentionBackgroundService> logger)
        {
            this.serviceProvider = serviceProvider;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            logger.LogInformation("Data Retention is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ApplyDataRetentionPoliciesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while executing data retention and cleanup policies.");
                }

                await Task.Delay(TimeSpan.FromDays(1), stoppingToken);
            }

            logger.LogInformation("Data Retention & Cleanup Service is stopping.");
        }

        private async Task ApplyDataRetentionPoliciesAsync(CancellationToken stoppingToken)
        {
            using var scope = serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

            var utcNow = DateTime.UtcNow;

            int deletedOtps = await dbContext.OTP
                .Where(o => o.Expiry <= utcNow || o.IsUsed)
                .ExecuteDeleteAsync(stoppingToken);

            if (deletedOtps > 0)
            {
                logger.LogInformation($"Successfully deleted {deletedOtps} expired/used OTP records.");
            }

            var notificationCutoff = utcNow.Subtract(TimeSpan.FromDays(7));
            int deletedNotifications = await dbContext.Notifications
                .Where(n => n.CreatedAt < notificationCutoff)
                .ExecuteDeleteAsync(stoppingToken);

            if (deletedNotifications > 0)
            {
                logger.LogInformation($"Successfully purged {deletedNotifications} expired notifications older than 7 days.");
            }

            var auditCutoff = utcNow.Subtract(TimeSpan.FromDays(365));
            int deletedAudits = await dbContext.AuditLogs
                .Where(a => a.LogTimestamp < auditCutoff)
                .ExecuteDeleteAsync(stoppingToken);

            if (deletedAudits > 0)
            {
                logger.LogInformation($"Successfully purged {deletedAudits} audit log records older than 365 days.");
            }

            var archiveCutoff = utcNow.AddDays(-30);

            var oldProducts = await dbContext.ArchivedProducts
                .Where(a => a.DateArchived < archiveCutoff)
                .ToListAsync(stoppingToken);

            var oldAccounts = await dbContext.ArchivedAccounts
                .Where(a => a.DateArchived < archiveCutoff)
                .ToListAsync(stoppingToken);

            if (oldProducts.Count > 0 || oldAccounts.Count > 0)
            {
                dbContext.ArchivedProducts.RemoveRange(oldProducts);
                dbContext.ArchivedAccounts.RemoveRange(oldAccounts);
                await dbContext.SaveChangesAsync(stoppingToken);

                logger.LogInformation("Archive cleanup removed {Products} products and {Accounts} accounts.", oldProducts.Count, oldAccounts.Count);
            }
        }
    }
}