namespace PMS.Application.Sync.DTOs;

public class SyncPreviewDto
{
    public List<SyncPreviewItem> Employees { get; set; } = [];
    public List<SyncPreviewItem> Departments { get; set; } = [];
    public List<ManagerChangePreview> ManagerChanges { get; set; } = [];
    public List<string> Errors { get; set; } = [];
    public SyncPreviewSummary Summary { get; set; } = new();
}

public class SyncPreviewItem
{
    public string Action { get; set; } = ""; // "New", "Update", "Deactivate", "Unchanged"
    public string SageId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Details { get; set; } = ""; // human-readable diff
}

public class ManagerChangePreview
{
    public string EmployeeName { get; set; } = "";
    public string? PreviousManager { get; set; }
    public string? NewManager { get; set; }
}

public class SyncPreviewSummary
{
    public int EmployeesCreated { get; set; }
    public int EmployeesUpdated { get; set; }
    public int EmployeesDeactivated { get; set; }
    public int EmployeesUnchanged { get; set; }
    public int DepartmentsCreated { get; set; }
    public int DepartmentsUpdated { get; set; }
    public int DepartmentsUnchanged { get; set; }
}
