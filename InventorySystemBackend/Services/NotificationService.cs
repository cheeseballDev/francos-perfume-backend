using FirebaseAdmin.Messaging;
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

        public async Task NotifyBranch(int branchId, string title, string message, string type, string? referenceId = null, int? excludeEmployeeId = null)
        {
            var branchPeople = await dbContext.EmployeeAuths
                .Join(dbContext.EmployeeProfiles,
                        auth => auth.EmployeeId,
                        profile => profile.EmployeeId,
                        (auth, profile) => new { auth.EmployeeId, profile.BranchId, auth.FcmToken, auth.EmployeeRole })
                .Where(x => x.BranchId == branchId
                            && x.EmployeeRole != "ADMIN"
                            && (excludeEmployeeId == null || x.EmployeeId != excludeEmployeeId))
                .Select(x => new { x.EmployeeId, x.FcmToken })
                .ToListAsync();

            var notifications = branchPeople.Select(employee => new Notifications
            {
                EmployeeId = employee.EmployeeId,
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

            foreach (var people in branchPeople.Where(m => !string.IsNullOrEmpty(m.FcmToken)))
            {
                await SendFcmPushAsync(people.FcmToken!, title, message, type, referenceId);
            }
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

            var fcmToken = await dbContext.EmployeeAuths
                .Where(e => e.EmployeeId == employeeId)
                .Select(e => e.FcmToken)
                .FirstOrDefaultAsync();

            if (!string.IsNullOrEmpty(fcmToken))
            {
                await SendFcmPushAsync(fcmToken, title, message, type, referenceId);
            }
        }

        private async Task SendFcmPushAsync(string fcmToken, string title, string body, string type, string? referenceId)
        {
            try
            {
                var fcmMessage = new Message()
                {
                    Token = fcmToken,
                    Notification = new Notification()
                    {
                        Title = title,
                        Body = body
                    },
                    Data = new Dictionary<string, string>()
                    {
                        { "type", type ?? "" },
                        { "referenceId", referenceId ?? "" }
                    }
                };

                await FirebaseMessaging.DefaultInstance.SendAsync(fcmMessage);
            }
            catch (FirebaseMessagingException ex) when (ex.MessagingErrorCode == MessagingErrorCode.Unregistered)
            {

                var employeeAuth = await dbContext.EmployeeAuths
                    .FirstOrDefaultAsync(e => e.FcmToken == fcmToken);

                if (employeeAuth != null)
                {
                    employeeAuth.FcmToken = null;
                    await dbContext.SaveChangesAsync();
                }

                Console.WriteLine($"Removed unregistered FCM token: {fcmToken}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to send FCM push notification: {ex.Message}");
            }
        }
    }
}


