using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DeliveryServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static System.Net.WebRequestMethods;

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
        private readonly DeliveryDispatchService deliveryDispatchService;
        private readonly DeliveryListDisplayService deliveryListDisplayService;

        public DeliveriesController(
            DatabaseContext dbContext,
            CreateFromRequestService createFromRequestService,
            ReceiveDeliveryService receiveDeliveryService,
            CloseRequestService closeRequestService,
            DeliveryDispatchService deliveryDispatchService,
            DeliveryListDisplayService deliveryListDisplayService)
        {
            this.dbContext = dbContext;
            this.createFromRequestService = createFromRequestService;
            this.receiveDeliveryService = receiveDeliveryService;
            this.closeRequestService = closeRequestService;
            this.deliveryDispatchService = deliveryDispatchService;
            this.deliveryListDisplayService = deliveryListDisplayService;
        }

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayDeliveries([FromQuery] DeliveryFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);

            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var result = await deliveryListDisplayService.DisplayDeliveries(filter, branchId, role);
            return Ok(result.Data);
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

            var result = await deliveryDispatchService.DispatchAsync(deliveryId, claims);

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
        public async Task<IActionResult> GetDeliveryDetails(int deliveryId)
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

                from_branch_name = delivery.from_branch,
                to_branch_name = delivery.to_branch,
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