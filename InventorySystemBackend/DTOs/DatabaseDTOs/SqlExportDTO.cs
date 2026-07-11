namespace InventorySystemBackend.DTOs.DatabaseDTOs
{
    public class SqlExportDTO
    {
        public bool ExportAllTables { get; set; }
        public List<string> SelectedTables { get; set; } = new();
        public bool IncludeTruncateStatements { get; set; } = false;
    }
}
