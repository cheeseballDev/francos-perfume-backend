namespace InventorySystemBackend.DTOs.DatabaseDTOs
{
    public class SqlExportResultDTO
    {
        public byte[] FileBytes { get; set; } = Array.Empty<byte>();
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = "application/sql";
    }
}
