using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class Employee : BaseEntity
{
    // Sage-synced fields
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? JobLevel { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime? HireDate { get; set; }
    public string? SageEmployeeId { get; set; }

    // Relationships
    public Guid? ManagerId { get; set; }
    public Employee? Manager { get; set; }
    public ICollection<Employee> DirectReports { get; set; } = new List<Employee>();

    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }

    // Goals collection — Goal entity will be added in Task 4
    // public ICollection<Goal> Goals { get; set; } = new List<Goal>();

    // PMS-owned fields
    public Role Role { get; set; } = Role.Employee;
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
    public PreferredChannel PreferredChannel { get; set; } = PreferredChannel.Web;
    public string? WhatsAppPinHash { get; set; }

    // Computed
    public string FullName => $"{FirstName} {LastName}";
}
