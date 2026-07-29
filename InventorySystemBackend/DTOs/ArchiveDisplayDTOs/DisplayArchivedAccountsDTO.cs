namespace InventorySystemBackend.DTOs.ArchiveDisplayDTOs
{
    public class DisplayArchivedAccountsDTO
    {
        public int AccountArchiveId { get; set; }
        public string? AccountArchiveDisplayId { get; set; }
        public string EmployeeDisplayId { get; set; }
        public int BranchId { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? MiddleName { get; set; }
        public string BranchLocation { get; set; }
        public string Email { get; set; }
        public string EmployeeRole { get; set; }
        public string ArchivedBy { get; set; }
        public DateTime DateArchived { get; set; }
    }
}