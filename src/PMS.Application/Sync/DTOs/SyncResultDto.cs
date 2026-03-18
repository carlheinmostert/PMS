namespace PMS.Application.Sync.DTOs;

public record SyncResultDto
{
    public int EmployeesCreated { get; set; }
    public int EmployeesUpdated { get; set; }
    public int EmployeesDeactivated { get; set; }
    public int EmployeesSkipped { get; set; }
    public int DepartmentsCreated { get; set; }
    public int DepartmentsUpdated { get; set; }
    public List<string> Errors { get; set; } = [];
    public List<string> ManagerChanges { get; set; } = [];
}
