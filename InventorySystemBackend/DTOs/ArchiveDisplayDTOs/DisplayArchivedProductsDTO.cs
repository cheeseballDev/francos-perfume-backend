namespace InventorySystemBackend.DTOs.ArchiveDisplayDTOs
{
    public class DisplayArchivedProductsDTO
    {
        public int ProductArchiveId { get; set; }
        public string? ProductArchiveDisplayId { get; set; }
        public string? ProductDisplayId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductType { get; set; } = string.Empty;
        public string? ProductGender { get; set; }
        public string? ProductBarcode { get; set; }
        public string? ArchivedBy { get; set; }
        public DateTime DateArchived { get; set; }
    }
}