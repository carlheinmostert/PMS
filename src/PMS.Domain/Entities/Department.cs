using PMS.Domain.Common;

namespace PMS.Domain.Entities;

public class Department : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? SageDepartmentId { get; set; }

    public Guid? ParentDepartmentId { get; set; }
    public Department? ParentDepartment { get; set; }
    public ICollection<Department> ChildDepartments { get; set; } = new List<Department>();

    public Guid? HeadId { get; set; }
    public Employee? Head { get; set; }

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
