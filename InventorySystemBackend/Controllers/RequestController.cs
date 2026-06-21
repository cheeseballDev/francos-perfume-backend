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

        public RequestController(
            DatabaseContext dbContext,
            CreateRequestService createRequestService,
            RequestApprovalService requestApprovalService,
            RequestListDisplayService requestListDisplayService)
        {
            this.dbContext = dbContext;
            this.createRequestService = createRequestService;
            this.requestApprovalService = requestApprovalService;
            this.requestListDisplayService = requestListDisplayService;
        }

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayRequests([FromQuery] RequestFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var result = await requestListDisplayService.DisplayRequests(filter, branchId, role);

            return Ok(result.Data);
        }
        

        [Authorize]
        [HttpGet("displayOne/{id:int}")]
        public async Task<IActionResult> RequestDetails(int id)
        {
            try
            {
                var request = await dbContext.Requests
                    .Include(r => r.FromBranch)
                    .Include(r => r.ToBranch)
                    .Include(r => r.Employee)
                    .Include(r => r.RequestItems)
                        .ThenInclude(ri => ri.Product)
                    .Include(r => r.RequestApprovals)
                        .ThenInclude(a => a.ApproverId)
                    .FirstOrDefaultAsync(r => r.request_id == id);

                if (request == null)
                {
                    return NotFound(new { message = "Request not found" });
                }

                var result = new DisplayRequestDetailsDTO
                {
                    request_id = request.request_id,
                    request_display_id = request.request_display_id,
                    from_branch_id = request.from_branch_id,
                    to_branch_id = request.to_branch_id,
                    requested_from = request.FromBranch != null ? request.FromBranch.branch_location : "Unknown",
                    delivered_to = request.ToBranch != null ? request.ToBranch.branch_location : "Unknown",
                    employee_display_id = request.Employee != null ? request.Employee.employee_display_id : "Unknown",
                    request_status = request.request_status,
                    request_message = request.request_message,
                    request_comment = request.request_comment,
                    request_date_submitted = request.request_date_submitted,

                    items = request.RequestItems
                        .Select(i => new DisplayRequestItemDetailsDTO
                        {
                            request_item_id = i.request_item_id,
                            product_display_id = i.Product != null ? i.Product.product_display_id : "Unknown",
                            product_name = i.Product != null ? i.Product.product_name : "Unknown",
                            requested_qty = i.requested_qty,
                            received_qty = i.received_qty,
                            item_status = i.item_status,
                            remarks = i.remarks
                        })
                        .ToList(),

                    approvals = request.RequestApprovals
                        .OrderBy(a => a.approval_order)
                        .Select(a => new DisplayRequestApprovalDetailsDTO
                        {
                            stage = a.stage,
                            status = a.status,
                            remarks = a.remarks,
                            approved_at = a.approved_at,
                            approver = a.ApproverId != null ? a.ApproverId.employee_display_id : null
                        })
                        .ToList()
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = $"Error loading request details: {ex.Message}" });
            }
        }

        [Authorize]
        [HttpPost("create")]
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
        public async Task<IActionResult> ApproveRequest(int requestId, ApproveRejectRequestDTO dto)
        {
            if (User == null || !User.Identity.IsAuthenticated || !User.Claims.Any())
                return Unauthorized(new { message = "Authentication failed. Token is missing or invalid." });

            var claims = new ClaimsGetter(User);
            var result = await requestApprovalService.ApproveRequestAsync(requestId, claims, dto.remarks);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result);
        }

        [Authorize]
        [HttpPatch("{requestId}/reject")]
        public async Task<IActionResult> RejectRequest(int requestId, ApproveRejectRequestDTO dto)
        {
            if (User == null || !User.Identity.IsAuthenticated || !User.Claims.Any())
                return Unauthorized(new { message = "Authentication failed. Token is missing or invalid." });

            var claims = new ClaimsGetter(User);
            var result = await requestApprovalService.RejectRequestAsync(requestId, claims, dto.remarks);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result);
        }
    }
}