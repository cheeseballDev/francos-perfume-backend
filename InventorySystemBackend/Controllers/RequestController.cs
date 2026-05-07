using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.RequestServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/request")]
    public class RequestController : ControllerBase
    {
        private readonly DatabaseContext dbContext;

        private readonly CreateRequestService createRequestService;

        private readonly RequestApprovalService requestApprovalService;

        public RequestController(
            DatabaseContext dbContext,
            CreateRequestService createRequestService,
           RequestApprovalService requestApprovalService)
        {
            this.dbContext = dbContext;
            this.createRequestService = createRequestService;
            this.requestApprovalService = requestApprovalService;
        }

        [Authorize]
        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayRequests(
            int page = 1,
            int pageSize = 20)
        {
            var claims = new ClaimsGetter(User);

            var userBranchId = int.Parse(claims.branchId);

            var query = dbContext.Requests
                .Include(r => r.FromBranch)
                .Include(r => r.ToBranch)
                .Include(r => r.Employee)
                .Include(r => r.RequestItems)
                    .ThenInclude(ri => ri.Product)
                .AsQueryable();


            if (claims.role.ToUpper() != "OWNER")
            {
                query = query.Where(r =>
                    r.from_branch_id == userBranchId ||
                    r.to_branch_id == userBranchId);
            }

            var totalRequests = await query.CountAsync();

            var totalPages = (int)Math.Ceiling(
                totalRequests / (double)pageSize);

            var requests = await query
                .OrderByDescending(r => r.request_date_submitted)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var displayList = requests.Select(r => new
            {
                r.request_id,
                r.request_display_id,

                requested_from =
                    r.FromBranch.branch_location,

                delivered_to =
                    r.ToBranch.branch_location,

                employee_display_id =
                    r.Employee.employee_display_id,

                r.request_status,
                r.request_message,
                r.request_comment,
                r.request_date_submitted,

                item_count =
                    r.RequestItems.Count
            });

            return Ok(new
            {
                totalRequests,
                totalPages,
                page,
                pageSize,
                data = displayList
            });
        }

        [Authorize]
        [HttpGet("displayOne/{id:int}")]
        public async Task<IActionResult> RequestDetails(int id)
        {
            var request = await dbContext.Requests
                .Include(r => r.FromBranch)
                .Include(r => r.ToBranch)
                .Include(r => r.Employee)

                .Include(r => r.RequestItems)
                    .ThenInclude(ri => ri.Product)

                .Include(r => r.RequestApprovals)
                    .ThenInclude(a => a.ApproverId)

                .FirstOrDefaultAsync(r =>
                    r.request_id == id);

            if (request == null)
            {
                return NotFound(new
                {
                    message = "Request not found"
                });
            }

            var result = new
            {
                request.request_id,
                request.request_display_id,
                requested_from = request.FromBranch.branch_location,
                delivered_to = request.ToBranch.branch_location,
                request.Employee.employee_display_id,
                request.request_status,
                request.request_message,
                request.request_comment,
                request.request_date_submitted,

                items = request.RequestItems.Select(i => new
                {
                    i.request_item_id,
                    i.Product.product_display_id,
                    i.Product.product_name,
                    i.requested_qty,
                    i.received_qty,
                    i.item_status,
                    i.remarks
                }),

                approvals = request.RequestApprovals
                    .OrderBy(a => a.approval_id)
                    .Select(a => new
                    {
                        a.stage,
                        a.status,
                        a.remarks,
                        a.approved_at,

                        approver =
                            a.ApproverId != null
                                ? a.ApproverId.employee_display_id
                                : null
                    })
            };

            return Ok(result);
        }
        [Authorize]
        [HttpPost("create")]
        public async Task<IActionResult> CreateRequest(
            CreateRequestDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await createRequestService
                .CreateRequestAsync(dto, claims);

            if (!result.Success)
            {
                return BadRequest(result.Message);
            }

            return Ok(result.Data);
        }

        [Authorize]
        [HttpPatch("{requestId}/approve")]
        public async Task<IActionResult> ApproveRequest(
            int requestId,
            ApproveRejectRequestDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await requestApprovalService
                .ApproveRequestAsync(
                    requestId,
                    int.Parse(claims.employeeId),
                    claims.role,
                    dto.remarks);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        }


        [Authorize]
        [HttpPatch("{requestId}/reject")]
        public async Task<IActionResult> RejectRequest(
            int requestId,
            ApproveRejectRequestDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await requestApprovalService
                .RejectRequestAsync(
                    requestId,
                    int.Parse(claims.employeeId),
                    claims.role,
                    dto.remarks);

            if (!result.Success)
                return BadRequest(result);

            return Ok(result);
        } 
    }
}