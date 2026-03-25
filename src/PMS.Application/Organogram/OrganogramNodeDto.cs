namespace PMS.Application.Organogram;

public record OrganogramNodeDto(
    Guid Id,
    Guid? ParentId,
    string Name,
    string? Title,
    Guid? DepartmentId,
    string? DepartmentName,
    int DirectReportsCount,
    bool IsDepartmentHead,
    string NodeType,        // "employee" or "department"
    int? EmployeeCount,     // department nodes only
    int? ChildDepartmentCount // department nodes only
);
