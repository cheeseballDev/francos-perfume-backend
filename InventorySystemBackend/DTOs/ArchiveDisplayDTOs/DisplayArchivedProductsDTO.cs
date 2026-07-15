namespace InventorySystemBackend.DTOs.ArchiveDisplayDTOs
{
    public class DisplayArchivedProductsDTO
    {
        public int ProductArchiveId { get; set; }
        public string ProductArchiveDisplayId { get; set; }
        public string ProductDisplayId { get; set; }
        public string ProductName { get; set; }
        public string ProductType { get; set; }
        public string ProductGender { get; set; }
        public string ProductBarcode { get; set; }
        public string ArchivedBy { get; set; }
        public DateTime DateArchived { get; set; }
    }
}