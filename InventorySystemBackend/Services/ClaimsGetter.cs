using System.Security.Claims;

namespace InventorySystemBackend.Services
{
    public class ClaimsGetter
    {
        private readonly ClaimsPrincipal user;

        public ClaimsGetter(ClaimsPrincipal user) => this.user = user;

        public string Role =>
            user.FindFirst(ClaimTypes.Role)?.Value?.ToLower()
            ?? throw new UnauthorizedAccessException("Role claim missing");

        public string EmployeeId =>
            user.FindFirst("employee_id")?.Value
            ?? throw new UnauthorizedAccessException("Employee ID claim missing");

        public string EmployeeDisplayId =>
            user.FindFirst("employee_display_id")?.Value
            ?? throw new UnauthorizedAccessException("Employee display ID missing");

        public string BranchId =>
            user.FindFirst("branch_id")?.Value
            ?? throw new UnauthorizedAccessException("Branch ID missing");

        public string BranchDisplayId
        {
            get
            {
                if (Role == "admin")
                    return "Admin";

                if(Role == "owner")
                    return "Owner";

                return user.FindFirst("branch_display_id")?.Value
                    ?? throw new UnauthorizedAccessException("Branch display ID missing");
            }
        }

        public string BranchLocation
        {
            get
            {
                if (Role == "admin")
                    return "Admin";
                if (Role == "owner")
                    return "Owner";
                return user.FindFirst("branch_location")?.Value
                    ?? throw new UnauthorizedAccessException("Branch location missing");
            }
        }


        public string EmployeeName =>
            user.FindFirst("employee_name")?.Value
            ?? throw new UnauthorizedAccessException("Employee name missing");

        public string EmployeeEmail =>
            user.FindFirst("employee_email")?.Value
            ?? throw new UnauthorizedAccessException("Employee email missing");
    }
}