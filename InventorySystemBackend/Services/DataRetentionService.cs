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

            var oldArchivedProducts = await dbContext.ArchivedProducts
                .Where(a => a.DateArchived < archiveCutoff)
                .ToListAsync(stoppingToken);

            var statusArchivedProducts = await dbContext.Products
                .Where(p => p.ProductStatus == "ARCHIVED")
                .ToListAsync(stoppingToken);

            var productIdsToDelete = oldArchivedProducts.Select(p => p.ProductId)
                .Concat(statusArchivedProducts.Select(p => p.ProductId))
                .Distinct()
                .ToList();

            if (productIdsToDelete.Count > 0)
            {
                var mainProductsToDelete = await dbContext.Products
                    .Where(p => productIdsToDelete.Contains(p.ProductId))
                    .ToListAsync(stoppingToken);

                if (mainProductsToDelete.Count > 0)
                {
                    dbContext.Products.RemoveRange(mainProductsToDelete);
                }

                if (oldArchivedProducts.Count > 0)
                {
                    dbContext.ArchivedProducts.RemoveRange(oldArchivedProducts);
                }

                await dbContext.SaveChangesAsync(stoppingToken);
                logger.LogInformation("Permanently removed {Count} archived products and their records.", productIdsToDelete.Count);
            }

            var oldArchivedAccounts = await dbContext.ArchivedAccounts
                .Where(a => a.DateArchived < archiveCutoff)
                .ToListAsync(stoppingToken);

            var statusArchivedAuths = await dbContext.EmployeeAuths
                .Where(e => e.AccountStatus == "ARCHIVED")
                .ToListAsync(stoppingToken);

            var employeeIdsToDelete = oldArchivedAccounts.Select(a => a.EmployeeId)
                .Concat(statusArchivedAuths.Select(e => e.EmployeeId))
                .Distinct()
                .ToList();

            if (employeeIdsToDelete.Count > 0)
            {
                var authsToDelete = await dbContext.EmployeeAuths
                    .Where(e => employeeIdsToDelete.Contains(e.EmployeeId))
                    .ToListAsync(stoppingToken);

                var profilesToDelete = await dbContext.EmployeeProfiles
                    .Where(p => employeeIdsToDelete.Contains(p.EmployeeId))
                    .ToListAsync(stoppingToken);

                if (authsToDelete.Count > 0)
                {
                    dbContext.EmployeeAuths.RemoveRange(authsToDelete);
                }

                if (profilesToDelete.Count > 0)
                {
                    dbContext.EmployeeProfiles.RemoveRange(profilesToDelete);
                }

                if (oldArchivedAccounts.Count > 0)
                {
                    dbContext.ArchivedAccounts.RemoveRange(oldArchivedAccounts);
                }

                await dbContext.SaveChangesAsync(stoppingToken);
                logger.LogInformation("Permanently removed {Count} archived accounts/profiles and their records.", employeeIdsToDelete.Count);
            }
        }
    }
}