using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.RequestServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/request")]
    public class RequestController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly CreateRequestService createRequestService;
        private readonly RequestApprovalService requestApprovalService;
        private readonly RequestListDisplayService requestListDisplayService;
        private readonly CancelRequestService cancelRequestService;

        public RequestController(
            DatabaseContext dbContext,
            CreateRequestService createRequestService,
            RequestApprovalService requestApprovalService,
            RequestListDisplayService requestListDisplayService,
            CancelRequestService cancelRequestService)
        {
            this.dbContext = dbContext;
            this.createRequestService = createRequestService;
            this.requestApprovalService = requestApprovalService;
            this.requestListDisplayService = requestListDisplayService;
            this.cancelRequestService = cancelRequestService;
        }

        [HttpGet("")]
        public async Task<IActionResult> DisplayRequests([FromQuery] RequestFilterDTO filter, CancellationToken cancellationToken)
        {
            var claims = new ClaimsGetter(User);
            var result = await requestListDisplayService.DisplayRequests(filter, claims, cancellationToken);
            return Ok(result.Data);
        }

        [Authorize]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> RequestDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await requestListDisplayService.RequestDetails(id, claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result);
        }

        [Authorize]
        [HttpPost("")]
        public async Task<IActionResult> CreateRequest(CreateRequestDTO dto)
        {
            if (User == null || !User.Identity.IsAuthenticated || !User.Claims.Any())
                return Unauthorized(new { message = "Authentication failed. Token is missing or invalid." });

            var claims = new ClaimsGetter(User);
            var result = await createRequestService.CreateRequestAsync(dto, claims);

            if (!result.Success)
            {
                return BadRequest(new { message = result.Message });
            }

            return Ok(result.Data);
        }

        [Authorize]
        [HttpPatch("{requestId}/approve")]
        public async Task<IActionResult> ApproveRequest(int requestId, List<ApproveRequestDTO> dto)
        {
            if (User == null || !User.Identity.IsAuthenticated || !User.Claims.Any())
                return Unauthorized(new { message = "Authentication failed. Token is missing or invalid." });

            var claims = new ClaimsGetter(User);
            var result = await requestApprovalService.ApproveRequestAsync(requestId, claims, dto);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result);
        }

        [Authorize]
        [HttpPatch("{requestId}/reject")]
        public async Task<IActionResult> RejectRequest(int requestId, [FromBody] RejectRequestDTO dto)
        {
            if (User == null || !User.Identity.IsAuthenticated || !User.Claims.Any())
                return Unauthorized(new { message = "Authentication failed. Token is missing or invalid." });

            var claims = new ClaimsGetter(User);
            var result = await requestApprovalService.RejectRequestAsync(requestId, claims, dto.Remarks);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpGet("filters")]
        public async Task<IActionResult> RequestFilters([FromQuery] int? branchId = null)
        {
            ClaimsGetter claims = new ClaimsGetter(User);
            var result = await requestListDisplayService.RequestFilters(claims, branchId);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("{requestId}/summary")]
        public async Task<IActionResult> RequestSummary(int requestId)
        {
            var result = await requestListDisplayService.RequestSummary(requestId);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpPatch("{requestId}/cancel")]
        public async Task<IActionResult> CancelRequest(int requestId)
        {
            var claims = new ClaimsGetter(User);
            var result = await cancelRequestService.CancelRequestAsync(requestId, claims);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result);
        }
    }
}