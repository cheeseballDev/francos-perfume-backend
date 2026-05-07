using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DeliveryDTOs;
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
        public async Task<IActionResult> DisplayDeliveries(
            int page = 1,
            int pageSize = 20)
        {
            var claims = new ClaimsGetter(User);

            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var query = dbContext.Deliveries
                .Include(d => d.Request)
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
                .Select(d => new
                {
                    d.delivery_id,
                    d.delivery_display_id,
                    d.delivery_direction,
                    d.delivery_status,
                    d.from_branch_name,
                    d.to_branch_name,
                    d.created_at,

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
            var delivery = await dbContext.Deliveries
                .Include(d => d.DeliveryItems)
                    .ThenInclude(i => i.Product)
                .Include(d => d.Request)
                .FirstOrDefaultAsync(d =>
                    d.delivery_id == deliveryId);

            if (delivery == null)
                return NotFound("Delivery not found");

            return Ok(new
            {
                delivery.delivery_id,
                delivery.delivery_display_id,
                delivery.delivery_status,
                delivery.delivery_direction,

                delivery.from_branch_name,
                delivery.to_branch_name,

                delivery.created_at,

                items = delivery.DeliveryItems.Select(i => new
                {
                    i.delivery_item_id,
                    i.product_id,
                    i.Product.product_name,
                    i.quantity,
                    i.status
                })
            });
        }
    }
}