using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.EmployeeServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EmployeesController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly EmployeeCreationService employeeCreationService;
        private readonly EmployeeUpdateProfileService employeeUpdateProfileService;
        private readonly EmployeeUpdateAuthService employeeUpdateAuthService;
        private readonly EmployeeListDisplayService employeeListDisplayService;
        private readonly IConfiguration configuration;
        public EmployeesController(DatabaseContext dbContext, IConfiguration configuration, 
            EmployeeCreationService employeeCreationService, 
            EmployeeUpdateProfileService employeeUpdateProfileService,
            EmployeeUpdateAuthService employeeUpdateAuthService,
            EmployeeListDisplayService employeeListDisplayService
            )
        {
            this.dbContext = dbContext;
            this.employeeCreationService = employeeCreationService;
            this.employeeUpdateProfileService = employeeUpdateProfileService;
            this.employeeUpdateAuthService = employeeUpdateAuthService;
            this.employeeListDisplayService = employeeListDisplayService;
            this.configuration = configuration;
        }
        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayEmployees([FromQuery] EmployeeFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await employeeListDisplayService.DisplayEmployees(filter, claims);
            return Ok(result.Data);
        }

        [HttpGet("displayOne/{id}")]
        public IActionResult DisplayEmployeeByID(int id)
        {
            var displayProfile = dbContext.EmployeeProfiles
                .Where(i => i.employee_id == id)
                .Select(i => new DisplayEmployeeProfileDTO
                {
                    employee_id = i.employee_id,
                    employee_display_id = i.employee_display_id,
                    branch_id = i.branch_id,
                    branch_display_id = i.Branch.branch_display_id,
                    employee_full_name = i.employee_full_name,
                    contact_number = i.contact_number,
                    address = i.address,
                    employee_shift = i.employee_shift,
                    account_created = i.account_created,
                    employee_image_url = i.employee_image_url
                })
                .FirstOrDefault();

            if (displayProfile == null)
            {
                return NotFound(new { message = "Profile not found" });
            }

            return Ok(displayProfile);
        }

        [HttpGet("profile")]
        public IActionResult GetProfile()
        {
            var claims = new ClaimsGetter(User);
            var employeeId = Convert.ToInt32(claims.employeeId);
            var displayProfile = dbContext.EmployeeProfiles
                .Where(i => i.employee_id == employeeId)
                .Select(i => new DisplayEmployeeProfileDTO
                {
                    employee_id = i.employee_id,
                    employee_display_id = i.employee_display_id,
                    branch_id = i.branch_id,
                    branch_display_id = i.Branch.branch_display_id,
                    employee_full_name = i.employee_full_name,
                    contact_number = i.contact_number,
                    address = i.address,
                    employee_shift = i.employee_shift,
                    account_created = i.account_created,
                    employee_image_url = i.employee_image_url
                })
                .FirstOrDefault();

            if (displayProfile == null)
            {
                return NotFound(new { message = "Profile not found" });
            }

            return Ok(displayProfile);
        }

        [AllowAnonymous] //remove this tag when deployed
        [HttpPost("add")]
        public async Task<IActionResult> AddEmployee(AddEmployeeDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await employeeCreationService.AddProfileAsync(dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);

        }

        [HttpPut("updateProfile/{id:int}")]
        public async Task<IActionResult> UpdateEmployeeProfile(int id, UpdateEmployeeProfileDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await employeeUpdateProfileService.UpdateProfileAsync(id, dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPut("updateAuth/{id:int}")]
        public async Task<IActionResult> UpdateEmployeeAuth(int id, UpdateEmployeeAuthDTO update)
        {
            var claims = new ClaimsGetter(User);

            var result = await employeeUpdateAuthService.UpdateEmployeeAuthAsync(id, update, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("resetPassword/{id:int}")]
        public async Task<IActionResult> ResetPassword(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await employeeUpdateAuthService.ResetPasswordAsync(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("deactivateAccount/{id:int}")]
        public async Task<IActionResult> DeactivateEmployee(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await employeeUpdateAuthService.DeactivateAccount(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }
    }
}
