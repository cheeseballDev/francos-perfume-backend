using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ArchivingController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly AccountArchivingService accountArchivingService;
        private readonly ProductArchivingService productArchivingService;
        private readonly ArchiveListDisplayService archiveDisplayService;
        
        public ArchivingController(DatabaseContext dbContext, 
            AccountArchivingService accountArchivingService, 
            ProductArchivingService productArchivingService,
            ArchiveListDisplayService archiveDisplayService)
        {
            this.dbContext = dbContext;
            this.accountArchivingService = accountArchivingService;
            this.productArchivingService = productArchivingService;
            this.archiveDisplayService = archiveDisplayService;
        }

        [HttpGet("account")]
        public async Task<IActionResult> DisplayArchivedAccounts([FromQuery] ArchiveAccountFilterDTO filter)
        {
            var result = await archiveDisplayService.DisplayArchivedAccounts(filter);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("product")]
        public async Task<IActionResult> DisplayArchivedProducts([FromQuery] ArchiveProductFilterDTO filter)
        {
            var result = await archiveDisplayService.DisplayArchivedProducts(filter);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpPatch("account/archive/{id:int}")]
        public async Task<IActionResult> ArchiveAccount(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await accountArchivingService.ArchiveAccount(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("account/restore/{id:int}")]
        public async Task<IActionResult> RestoreArchivedAccount(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await accountArchivingService.RestoreAccount(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("product/restore/{id:int}")]
        public async Task<IActionResult> RestoreArchivedProduct(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await productArchivingService.RestoreProduct(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("product/archive/{id:int}")]
        public async Task<IActionResult> ArchiveProduct(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await productArchivingService.ArchiveProduct(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpGet("account/{id:int}")]
        public async Task<IActionResult> ArchiveAccountDetails(int id)
        {
            var result = await archiveDisplayService.DisplayArchiveAccountDetails(id);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [HttpGet("product/{id:int}")]
        public async Task<IActionResult> ArchiveProductDetails(int id)
        {
            var result = await archiveDisplayService.DisplayArchiveProductDetails(id);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [AllowAnonymous]
        [HttpGet("account/filters")]
        public async Task<IActionResult> ArchiveAccountFilters()
        {
            var result = await archiveDisplayService.ArchiveAccountFilters();
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("product/filters")]
        public async Task<IActionResult> ArchiveProductFilters()
        {
            var result = await archiveDisplayService.ArchiveProductFilters();
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }
    }
}
