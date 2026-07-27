using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DeliveryServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using Microsoft.AspNetCore.Authorization;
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
        private readonly DeliveryCancelService deliveryCancelService;

        public DeliveriesController(
            DatabaseContext dbContext,
            CreateFromRequestService createFromRequestService,
            ReceiveDeliveryService receiveDeliveryService,
            CloseRequestService closeRequestService,
            DeliveryDispatchService deliveryDispatchService,
            DeliveryListDisplayService deliveryListDisplayService,
            DeliveryCancelService deliveryCancelService)
        {
            this.dbContext = dbContext;
            this.createFromRequestService = createFromRequestService;
            this.receiveDeliveryService = receiveDeliveryService;
            this.closeRequestService = closeRequestService;
            this.deliveryDispatchService = deliveryDispatchService;
            this.deliveryListDisplayService = deliveryListDisplayService;
            this.deliveryCancelService = deliveryCancelService;
        }

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayDeliveries([FromQuery] DeliveryFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await deliveryListDisplayService.DisplayDeliveries(filter, claims);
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
        public async Task<IActionResult> ReceiveDelivery(int deliveryId,[FromBody] ReceiveDeliveryDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await receiveDeliveryService.ReceiveDeliveryAsync(deliveryId, dto, claims);

            if (!result.Success)return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("closeRequest/{requestId:int}")]
        public async Task<IActionResult> CloseRequest(int requestId)
        {
            var result = await closeRequestService.CloseRequestAsync(requestId);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpGet("displayDeliveryDetails/{deliveryId:int}")]
        public async Task<IActionResult> GetDeliveryDetails(int deliveryId)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.BranchId);
            var result = await deliveryListDisplayService.DisplayDeliveryDetails(deliveryId, claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpPost("cancel/{deliveryId:int}")]
        public async Task<IActionResult> CancelDelivery(int deliveryId)
        {
            ClaimsGetter claims = new ClaimsGetter(User);

            var result = await deliveryCancelService.CancelDelivery(deliveryId, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("displayDeliveryFilters")]
        public async Task<IActionResult> DisplayDeliveryFilters()
        {
            var result = await deliveryListDisplayService.DeliveryFilters();
            if(!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }
    }
}