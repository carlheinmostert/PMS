using PMS.Application.Employees.DTOs;

namespace PMS.Application.Departments.DTOs;

public record DepartmentDetailDto(
    Guid Id, string Name, Guid? HeadId, Guid? ParentDepartmentId,
    string? HeadName, string? ParentDepartmentName,
    List<EmployeeSummaryDto> Employees
);
