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

        [HttpGet("{id:int}")]
        public async Task<IActionResult> DisplayOneAccount(int id)
        {
            var result = await accountListDisplayService.DisplayAccountById(id);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpPost("")]
        public async Task<IActionResult> AddNewAccount(AddEmployeeDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountCreationService.AddNewAccountAsync(dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("update/{id:int}")]
        public async Task<IActionResult> UpdateAccountDetails(int id, UpdateEmployeeProfileDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateProfileService.UpdateAccountDetailsAsync(id, dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("update/password/{id:int}")]
        public async Task<IActionResult> UpdateAccountPassword(int id, [FromBody] UpdatePasswordDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateAuthService.UpdateAccountPasswordAsync(id, dto, claims);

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
        public async Task<IActionResult> ResetAccountPassword(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await accountUpdateAuthService.ResetAccountPasswordAsync(id, claims);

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

        [AllowAnonymous]
        [HttpGet("accountFilters")]
        public async Task<IActionResult> AccountFilters()
        {
            var result = await accountListDisplayService.AccountFilters();

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }
    }
}