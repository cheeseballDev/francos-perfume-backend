using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DeliveryServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DeliveriesController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly CreateFromRequestService createFromRequestService;
        private readonly ReceiveDeliveryService receiveDeliveryService;
        private readonly CloseRequestService closeRequestService;

        public DeliveriesController(
            DatabaseContext dbContext,
            CreateFromRequestService createFromRequestService,
            ReceiveDeliveryService receiveDeliveryService,
            CloseRequestService closeRequestService)
        {
            this.dbContext = dbContext;
            this.createFromRequestService = createFromRequestService;
            this.receiveDeliveryService = receiveDeliveryService;
            this.closeRequestService = closeRequestService;
        }

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayDeliveries(int page = 1, int pageSize = 20)
        {
            var claims = new ClaimsGetter(User);

            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var query = dbContext.Deliveries
                .Include(d => d.DeliveryItems)
                .AsQueryable();

            if (role != "OWNER")
            {
                query = query.Where(d =>
                    d.from_branch_id == branchId ||
                    d.to_branch_id == branchId);
            }

            var total = await query.CountAsync();

            var data = await query
                .OrderByDescending(d => d.created_at)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(d => new DisplayDeliveryDTO
                {
                    delivery_display_id = d.delivery_display_id,

                    direction =
                        d.from_branch_id == branchId ? "OUTBOUND" : "INBOUND",

                    delivery_status = d.delivery_status,
                    from_branch_name = d.from_branch_name,
                    to_branch_name = d.to_branch_name,
                    created_at = d.created_at,
                    item_count = d.DeliveryItems.Count
                })
                .ToListAsync();

            return Ok(new
            {
                total,
                page,
                pageSize,
                data
            });
        }

        [HttpPost("createFromRequest/{requestId:int}")]
        public async Task<IActionResult> CreateFromRequest(int requestId)
        {
            var claims = new ClaimsGetter(User);

            var result = await createFromRequestService
                .CreateFromRequestAsync(requestId, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPost("dispatch/{deliveryId:int}")]
        public async Task<IActionResult> DispatchDelivery(int deliveryId)
        {
            var claims = new ClaimsGetter(User);

            var delivery = await dbContext.Deliveries
                .Include(d => d.DeliveryItems)
                .FirstOrDefaultAsync(d => d.delivery_id == deliveryId);

            if (delivery == null)
                return NotFound("Delivery not found");

            if (delivery.delivery_status != "FOR DISPATCH")
                return BadRequest("Delivery is not ready for dispatch");

            delivery.delivery_status = "IN TRANSIT";

            foreach (var item in delivery.DeliveryItems)
            {
                item.status = "IN TRANSIT";
            }

            var request = await dbContext.Requests
                .FirstOrDefaultAsync(r => r.request_id == delivery.request_id);

            if (request != null)
            {
                request.request_status = "IN TRANSIT";
            }

            dbContext.AuditLogs.Add(new AuditLogs
            {
                employee_display_id = claims.employeeDisplayId,
                branch_display_id = claims.branchDisplayId,
                log_action = $"Dispatched Delivery {delivery.delivery_display_id}",
                log_module = "Delivery",
                log_timestamp = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();

            return Ok(new
            {
                delivery.delivery_id,
                delivery.delivery_status
            });
        }

        [HttpPost("receive/{deliveryId:int}")]
        public async Task<IActionResult> ReceiveDelivery(
            int deliveryId,
            [FromBody] ReceiveDeliveryDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await receiveDeliveryService
                .ReceiveDeliveryAsync(deliveryId, dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("closeRequest/{requestId:int}")]
        public async Task<IActionResult> CloseRequest(int requestId)
        {
            var result = await closeRequestService
                .CloseRequestAsync(requestId);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpGet("{deliveryId:int}")]
        public async Task<IActionResult> GetDelivery(int deliveryId)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);

            var delivery = await dbContext.Deliveries
                .Include(d => d.DeliveryItems)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(d => d.delivery_id == deliveryId);

            if (delivery == null)
                return NotFound("Delivery not found");

            var result = new DisplayDeliveryDetailsDTO
            {
                delivery_id = delivery.delivery_id,
                delivery_display_id = delivery.delivery_display_id,

                delivery_status = delivery.delivery_status,

                direction =
                    delivery.from_branch_id == branchId
                        ? "OUTBOUND"
                        : "INBOUND",

                from_branch_name = delivery.from_branch_name,
                to_branch_name = delivery.to_branch_name,
                created_at = delivery.created_at,

                items = delivery.DeliveryItems
                    .Select(i => new DeliveryItemDTO
                    {
                        delivery_item_id = i.delivery_item_id,
                        product_id = i.product_id,
                        product_name = i.Product.product_name,
                        quantity = i.quantity,
                        status = i.status
                    })
                    .ToList()
            };

            return Ok(result);
        }
    }
}