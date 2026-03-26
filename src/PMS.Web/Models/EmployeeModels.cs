namespace PMS.Web.Models;

public class EmployeeListDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Title { get; set; }
    public string Role { get; set; } = "";
    public Guid? DepartmentId { get; set; }
    public Guid? ManagerId { get; set; }
    public string? PhoneNumber { get; set; }
    public string PreferredChannel { get; set; } = "Web";
    public DateTime? HireDate { get; set; }
    public string Status { get; set; } = "Active";
    public string? JobLevel { get; set; }
    public string? DepartmentName { get; set; }
    public string? ManagerName { get; set; }
}

public class EmployeeDetailModel
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string? Title { get; set; }
    public string Role { get; set; } = "";
    public Guid? DepartmentId { get; set; }
    public Guid? ManagerId { get; set; }
    public string? PhoneNumber { get; set; }
    public string PreferredChannel { get; set; } = "Web";
    public DateTime? HireDate { get; set; }
    public string Status { get; set; } = "Active";
    public string? JobLevel { get; set; }
    public string? DepartmentName { get; set; }
    public string? ManagerName { get; set; }
    public List<EmployeeSummaryModel> DirectReports { get; set; } = [];
    public int GoalCount { get; set; }
    public List<GoalSummaryModel> Goals { get; set; } = [];
    public bool HasPinSetup { get; set; }
    public int PinFailedAttempts { get; set; }
    public bool IsPinLocked { get; set; }
    public DateTime? PinLockedUntil { get; set; }
}

public class EmployeeSummaryModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string? Title { get; set; }
    public string? ManagerName { get; set; }
}

public class UpdateEmployeeModel
{
    public string? Role { get; set; }
    public string? PhoneNumber { get; set; }
    public string? PreferredChannel { get; set; }
    public Guid? ManagerId { get; set; }
    public bool ClearManager { get; set; }
    public Guid? DepartmentId { get; set; }
    public bool ClearDepartment { get; set; }
}
