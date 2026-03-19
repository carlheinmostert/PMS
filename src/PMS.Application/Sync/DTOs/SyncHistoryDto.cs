namespace PMS.Application.Sync.DTOs;

public class SyncHistoryDto
{
    public Guid Id { get; set; }
    public DateTime SyncedAt { get; set; }
    public string Status { get; set; } = "";
    public string? TriggeredByName { get; set; }
    public int EmployeesCreated { get; set; }
    public int EmployeesUpdated { get; set; }
    public int EmployeesDeactivated { get; set; }
    public int DepartmentsCreated { get; set; }
    public int DepartmentsUpdated { get; set; }
    public List<string>? Errors { get; set; }
}
