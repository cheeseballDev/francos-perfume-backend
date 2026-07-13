using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.EmployeeServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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

        public EmployeesController(
            DatabaseContext dbContext,
            IConfiguration configuration,
            EmployeeCreationService employeeCreationService,
            EmployeeUpdateProfileService employeeUpdateProfileService,
            EmployeeUpdateAuthService employeeUpdateAuthService,
            EmployeeListDisplayService employeeListDisplayService)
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

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpGet("displayOne/{id}")]
        public async Task<IActionResult> DisplayEmployeeByID(int id)
        {
            var result = await employeeListDisplayService.DisplayEmployeeById(id);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var claims = new ClaimsGetter(User);
            var result = await employeeListDisplayService.GetProfile(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [AllowAnonymous]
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

        [HttpPut("updatePassword/{id:int}")]
        public async Task<IActionResult> UpdatePassword(int id, [FromBody] UpdatePasswordDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await employeeUpdateAuthService.UpdatePasswordAsync(id, dto, claims);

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

        [HttpPut("resetPassword/{id:int}")]
        public async Task<IActionResult> ResetPassword(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await employeeUpdateAuthService.ResetPasswordAsync(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPut("deactivate/{id:int}")]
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