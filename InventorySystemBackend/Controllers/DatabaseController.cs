using Microsoft.AspNetCore.Mvc;
using InventorySystemBackend.Services.DatabaseServices;
using InventorySystemBackend.DTOs.DatabaseDTOs;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DatabaseController : ControllerBase
    {
        private readonly DatabaseExportService databaseExportService;
        private readonly DatabaseImportService databaseImportService;

        public DatabaseController(DatabaseExportService databaseExportService, DatabaseImportService databaseImportService)
        {
            this.databaseExportService = databaseExportService;
            this.databaseImportService = databaseImportService;
        }

        [HttpPost("export")]
        public async Task<IActionResult> Export([FromBody] SqlExportDTO dto, CancellationToken ct)
        {
            var result = await databaseExportService.ExportSqlAsync(dto, ct);
            return File(result.FileBytes, result.ContentType, result.FileName);
        }

        [HttpPost("import")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Import([FromForm] SqlImportDTO dto, CancellationToken ct)
        {
            if (dto.File == null || dto.File.Length == 0)
                return BadRequest("No SQL file uploaded.");

            var result = await databaseImportService.ImportSqlAsync(dto.File, ct);

            return result.Success ? Ok(result) : BadRequest(result);
        }
    }
}
