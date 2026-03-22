namespace PMS.Web.Models;

public class DepartmentSummaryModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? HeadName { get; set; }
}

public class DepartmentListDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Guid? HeadId { get; set; }
    public Guid? ParentDepartmentId { get; set; }
    public int EmployeeCount { get; set; }
    public string? HeadName { get; set; }
}

public class DepartmentDetailModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Guid? HeadId { get; set; }
    public Guid? ParentDepartmentId { get; set; }
    public string? HeadName { get; set; }
    public string? ParentDepartmentName { get; set; }
    public List<EmployeeSummaryModel> Employees { get; set; } = [];
    public List<DepartmentSummaryModel> ChildDepartments { get; set; } = [];
}

public class UpdateDepartmentModel
{
    public Guid? HeadId { get; set; }
}

public class DepartmentTreeNode
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public Guid? ParentDepartmentId { get; set; }
    public int EmployeeCount { get; set; }
    public string? HeadName { get; set; }
    public List<DepartmentTreeNode> Children { get; set; } = [];

    public string DisplayText => $"{Name} ({EmployeeCount})";
}
