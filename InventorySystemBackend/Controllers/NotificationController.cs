using Microsoft.EntityFrameworkCore;
using InventorySystemBackend.Data;
using InventorySystemBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly NotificationService notificationService;

        public NotificationController(DatabaseContext dbContext, NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.notificationService = notificationService;
        }

        [AllowAnonymous]
        [HttpGet("")]
        public async Task<IActionResult> GetNotifications()
        {
            var claims = new ClaimsGetter(User);
            var employeeId = int.Parse(claims.EmployeeId);

            var notifications = await dbContext.Notifications
                .Where(n => n.EmployeeId == employeeId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .Select(n => new
                {
                    n.NotificationId,
                    n.Title,
                    n.Message,
                    n.Type,
                    n.ReferenceId,
                    n.IsRead,
                    n.CreatedAt
                })
                .ToListAsync();

            var unreadCount = await dbContext.Notifications
                .CountAsync(n => n.EmployeeId == employeeId && !n.IsRead);

            return Ok(new { notifications, unreadCount });
        }

        [AllowAnonymous]
        [HttpPatch("{id:int}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var claims = new ClaimsGetter(User);
            var employeeId = int.Parse(claims.EmployeeId);

            var notification = await dbContext.Notifications
                .FirstOrDefaultAsync(n => n.NotificationId == id && n.EmployeeId == employeeId);

            if (notification == null)
                return NotFound();

            notification.IsRead = true;
            await dbContext.SaveChangesAsync();

            return Ok();
        }

        [AllowAnonymous]
        [HttpPatch("read-all")]
        public async Task<IActionResult> MarkAllAsRead()
        {
            var claims = new ClaimsGetter(User);
            var employeeId = int.Parse(claims.EmployeeId);

            await dbContext.Notifications
                .Where(n => n.EmployeeId == employeeId && !n.IsRead)
                .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));

            return Ok();
        }
    }
}
