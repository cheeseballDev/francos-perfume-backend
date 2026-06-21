using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ArchiveDisplayDTOs;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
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

        [HttpPut("archivedAccountDetails/{id:int}")]
        public async Task<IActionResult> ArchiveAccountDetails(int id)
        {
            var archivedAccount = dbContext.ArchivedAccounts
                .Where(i => i.account_archive_id == id)
                .Select(i => new DisplayArchivedAccountsDTO
                {
                    account_archive_id = i.account_archive_id,
                    account_archive_display_id = i.account_archive_display_id,
                    employee_display_id = i.employee_display_id,
                    branch_id = i.branch_id,
                    email = i.email,
                    role = i.employee_role,
                    archived_by = i.archived_by,
                    date_archived = i.date_archived
                })
                .FirstOrDefault();

            if (archivedAccount == null)
            {
                return NotFound(new { message = "Account not found" });
            }

            return Ok(archivedAccount);
        }

        [HttpPut("archivedProductDetails/{id:int}")]
        public async Task<IActionResult> ArchiveProductDetails(int id)
        {
            var archivedProduct = dbContext.ArchivedProducts
                .Where(i => i.product_archive_id == id)
                .Select(i => new DisplayArchivedProductsDTO
                {
                    product_archive_id = i.product_archive_id,
                    product_archive_display_id = i.product_archive_display_id,
                    product_display_id = i.product_display_id,
                    product_name = i.product_name,
                    product_type = i.product_type,
                    product_gender = i.product_gender,
                    product_barcode = i.product_barcode,
                    archived_by = i.archived_by,
                    date_archived = i.date_archived
                })
                .FirstOrDefault();

            if (archivedProduct == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            return Ok(archivedProduct);
        }

        [HttpGet("displayArchivedAccounts")]
        public async Task<IActionResult> DisplayArchivedAccounts([FromQuery] ArchiveAccountFilterDTO filter)
        {
            var result = await archiveDisplayService.DisplayArchivedAccounts(filter);
            return Ok(result.Data);
        }

        [HttpGet("displayArchivedProducts")]
        public async Task<IActionResult> DisplayArchivedProducts([FromQuery] ArchiveProductFilterDTO filter)
        {
            var result = await archiveDisplayService.DisplayArchivedProducts(filter);
            return Ok(result.Data);
        }
    }
}
