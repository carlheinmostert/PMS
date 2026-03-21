namespace PMS.Web.Models;

public class OrganogramNodeModel
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public Guid? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int DirectReportsCount { get; set; }
    public bool IsDepartmentHead { get; set; }
    public string NodeType { get; set; } = "employee";
    public int? EmployeeCount { get; set; }
    public int? ChildDepartmentCount { get; set; }
}
