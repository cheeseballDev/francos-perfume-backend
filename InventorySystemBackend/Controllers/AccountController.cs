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
    public class AccountController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly AccountCreationService accountCreationService;
        private readonly AccountUpdateProfileService accountUpdateProfileService;
        private readonly AccountUpdateAuthService accountUpdateAuthService;
        private readonly AccountListDisplayService accountListDisplayService;
        private readonly IConfiguration configuration;

        public AccountController(
            DatabaseContext dbContext,
            IConfiguration configuration,
            AccountCreationService accountCreationService,
            AccountUpdateProfileService accountUpdateProfileService,
            AccountUpdateAuthService accountUpdateAuthService,
            AccountListDisplayService accountListDisplayService)
        {
            this.dbContext = dbContext;
            this.accountCreationService = accountCreationService;
            this.accountUpdateProfileService = accountUpdateProfileService;
            this.accountUpdateAuthService = accountUpdateAuthService;
            this.accountListDisplayService = accountListDisplayService;
            this.configuration = configuration;
        }

        [HttpGet("displayAccounts")]
        public async Task<IActionResult> DisplayAccounts([FromQuery] AccountFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountListDisplayService.DisplayAccounts(filter, claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpGet("accountDetails/{id}")]
        public async Task<IActionResult> AccountDetails(int id)
        {
            var result = await accountListDisplayService.DisplayAccountById(id);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpPost("addAccount")]
        public async Task<IActionResult> AddAccount(AddEmployeeDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountCreationService.AddProfileAsync(dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("update/{id:int}")]
        public async Task<IActionResult> UpdateAccountProfile(int id, UpdateEmployeeProfileDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateProfileService.UpdateProfileAsync(id, dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("update/password/{id:int}")]
        public async Task<IActionResult> UpdatePassword(int id, [FromBody] UpdatePasswordDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateAuthService.UpdatePasswordAsync(id, dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("update/auth/{id:int}")]
        public async Task<IActionResult> UpdateAccountAuth(int id, UpdateEmployeeAuthDTO update)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateAuthService.UpdateEmployeeAuthAsync(id, update, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("reset/password/{id:int}")]
        public async Task<IActionResult> ResetPassword(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateAuthService.ResetPasswordAsync(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("deactivate/{id:int}")]
        public async Task<IActionResult> DeactivateAccount(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateAuthService.DeactivateAccount(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }
    }
}