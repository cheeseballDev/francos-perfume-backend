using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.FilterDTOs.InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.ProductDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class BarcodeListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public BarcodeListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayBarcodes(BarcodeFilterDTO filter)
        {
            var query = dbContext.Products
                .Where(p => p.ProductStatus == null || p.ProductStatus.ToUpper() != "ARCHIVED")
                .Where(p => !string.IsNullOrWhiteSpace(p.ProductBarcode))
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(p => 
                    EF.Functions.ILike(p.ProductName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(p.ProductBarcode!, $"%{filter.Search}%") ||
                    EF.Functions.ILike(p.ProductId.ToString(), $"%{filter.Search}%"));
            }

            var totalBarcodes = await query.CountAsync();

            var totalBarcodePages = (int)Math.Ceiling(
                totalBarcodes / (double)filter.PageSize);

            var barcodes = await query
                .OrderBy(p => p.ProductName)
                .ThenBy(p => p.ProductId)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.ProductBarcode
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalBarcodes,
                totalBarcodePages,
                filter.PageCount,
                filter.PageSize,
                data = barcodes
            });
        }

        public async Task<ServiceResult> DisplayBarcodeById(int id)
        {
            var barcode = await dbContext.Products
                .Where(p => p.ProductId == id)
                .Select(p => new
                {
                    p.ProductId,
                    p.ProductName,
                    p.ProductBarcode
                })
                .ToListAsync();

            if (barcode == null || barcode.Count == 0)
                return ServiceResult.Fail("Barcode not found");

            return ServiceResult.Ok(new
            {
                data = barcode
            });
        }
    }
}