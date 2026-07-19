namespace InventorySystemBackend.DTOs.ArchiveDisplayDTOs
{
    public class DisplayArchivedAccountsDTO
    {
        public int AccountArchiveId { get; set; }
        public string? AccountArchiveDisplayId { get; set; }
        public string? EmployeeDisplayId { get; set; }
        public int BranchId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? EmployeeRole { get; set; }
        public string? ArchivedBy { get; set; }
        public DateTime DateArchived { get; set; }
    }
}