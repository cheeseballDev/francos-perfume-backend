namespace InventorySystemBackend.DTOs.FilterDTOs
{
    namespace InventorySystemBackend.DTOs.FilterDTOs
    {
        public class BarcodeFilterDTO
        {
            public string? Search { get; set; }
            public int PageCount { get; set; } = 1;
            public int PageSize { get; set; } = 20;
        }
    }
}
