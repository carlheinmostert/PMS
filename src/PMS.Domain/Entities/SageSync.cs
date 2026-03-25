using PMS.Domain.Common;

namespace PMS.Domain.Entities;

public class SageSync : BaseEntity
{
    public DateTime SyncedAt { get; set; }
    public string Status { get; set; } = string.Empty; // "Pending" | "Completed" | "Failed"

    public int EmployeesProcessed { get; set; }
    public int DepartmentsProcessed { get; set; }
    public int EmployeesCreated { get; set; }
    public int EmployeesUpdated { get; set; }
    public int EmployeesDeactivated { get; set; }
    public int DepartmentsCreated { get; set; }
    public int DepartmentsUpdated { get; set; }

    public string? Errors { get; set; } // JSON

    public Guid? TriggeredById { get; set; }
    public Employee? TriggeredBy { get; set; }
}
