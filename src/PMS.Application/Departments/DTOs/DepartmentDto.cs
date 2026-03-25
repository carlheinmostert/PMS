namespace PMS.Application.Departments.DTOs;

public record DepartmentDto(Guid Id, string Name, Guid? HeadId, Guid? ParentDepartmentId,
    int EmployeeCount, string? HeadName);
