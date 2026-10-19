using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class NotificationService
    {
        private readonly DatabaseContext dbContext;

        public NotificationService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task NotifyBranch(int branchId, string title, string message, string type, string? referenceId = null)
        {
            var managers = await dbContext.EmployeeProfiles
                .Where(e => e.BranchId == branchId &&
                    (e.EmployeeAuths.EmployeeRole == "MANAGER" || e.EmployeeAuths.EmployeeRole == "OWNER"))
                .Select(e => e.EmployeeId)
                .ToListAsync();

            var notifications = managers.Select(employeeId => new Notifications
            {
                EmployeeId = employeeId,
                BranchId = branchId,
                Title = title,
                Message = message,
                Type = type,
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            dbContext.Notifications.AddRange(notifications);
            await dbContext.SaveChangesAsync();
        }

        public async Task NotifyEmployee(int employeeId, int branchId, string title, string message, string type, string? referenceId = null)
        {
            dbContext.Notifications.Add(new Notifications
            {
                EmployeeId = employeeId,
                BranchId = branchId,
                Title = title,
                Message = message,
                Type = type,
                ReferenceId = referenceId,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            });
            await dbContext.SaveChangesAsync();
        }
    }
}
