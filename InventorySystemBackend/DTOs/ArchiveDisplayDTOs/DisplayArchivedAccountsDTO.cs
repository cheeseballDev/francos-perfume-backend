namespace InventorySystemBackend.DTOs.ArchiveDisplayDTOs
{
    public class DisplayArchivedAccountsDTO
    {
        public int AccountArchiveId { get; set; }
        public string? AccountArchiveDisplayId { get; set; }
        public string EmployeeDisplayId { get; set; } = string.Empty;
        public int BranchId { get; set; }
        public string? BranchName { get; set; }
        public string Email { get; set; } = string.Empty;
        public string EmployeeRole { get; set; } = string.Empty;
        public string ArchivedBy { get; set; } = string.Empty;
        public DateTime DateArchived { get; set; }
    }
}