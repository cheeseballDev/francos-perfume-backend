using InventorySystemBackend.Data;
using Microsoft.EntityFrameworkCore;

public class OTPCleanupService : BackgroundService
{
    private readonly IServiceProvider serviceProvider;
    private readonly ILogger<OTPCleanupService> logger;

    public OTPCleanupService(IServiceProvider sp, ILogger<OTPCleanupService> iLogger)
    {
        serviceProvider = sp;
        logger = iLogger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("OTP Cleanup Service is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DeleteExpiredOtpsAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "An error occurred while cleaning up expired OTP records.");
            }

            await Task.Delay(TimeSpan.FromDays(1), stoppingToken);
        }

        logger.LogInformation("OTP Cleanup Service is stopping.");
    }

    private async Task DeleteExpiredOtpsAsync()
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<DatabaseContext>();

        var currentTime = DateTime.UtcNow;

        int deletedCount = await dbContext.OTP
            .Where(o => o.Expiry <= currentTime || o.IsUsed)
            .ExecuteDeleteAsync();

        if (deletedCount > 0)
        {
            logger.LogInformation("Successfully deleted {Count} expired OTP records.", deletedCount);
        }
    }
}