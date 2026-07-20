using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ArchiveDisplayDTOs;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.InventoryServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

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

        [HttpPut("archiveAccount/{id:int}")]
        public async Task<IActionResult> ArchiveAccount(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await accountArchivingService.ArchiveAccount(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPut("archiveProduct/{id:int}")]
        public async Task<IActionResult> ArchiveProduct(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await productArchivingService.ArchiveProduct(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpGet("archivedAccountDetails/{id:int}")]
        public async Task<IActionResult> ArchiveAccountDetails(int id)
        {
            var result = await archiveDisplayService.DisplayArchiveAccountDetails(id);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [HttpGet("archivedProductDetails/{id:int}")]
        public async Task<IActionResult> ArchiveProductDetails(int id)
        {
            var result = await archiveDisplayService.DisplayArchiveProductDetails(id);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [HttpGet("displayArchivedAccounts")]
        public async Task<IActionResult> DisplayArchivedAccounts([FromQuery] ArchiveAccountFilterDTO filter)
        {
            var result = await archiveDisplayService.DisplayArchivedAccounts(filter);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [HttpGet("displayArchivedProducts")]
        public async Task<IActionResult> DisplayArchivedProducts([FromQuery] ArchiveProductFilterDTO filter)
        {
            var result = await archiveDisplayService.DisplayArchivedProducts(filter);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [HttpPut("restoreAccount/{id:int}")]
        public async Task<IActionResult> RestoreAccount(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await accountArchivingService.RestoreAccount(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPut("restoreProduct/{id:int}")]
        public async Task<IActionResult> RestoreProduct(int id)
        {
            var claims = new ClaimsGetter(User);

            var result = await productArchivingService.RestoreProduct(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }
    }
}
