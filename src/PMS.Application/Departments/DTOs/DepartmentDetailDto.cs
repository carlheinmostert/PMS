using PMS.Application.Employees.DTOs;

namespace PMS.Application.Departments.DTOs;

public record DepartmentSummaryDto(Guid Id, string Name, string? HeadName = null);

public record DepartmentDetailDto(
    Guid Id, string Name, Guid? HeadId, Guid? ParentDepartmentId,
    string? HeadName, string? ParentDepartmentName,
    List<EmployeeSummaryDto> Employees,
    List<DepartmentSummaryDto>? ChildDepartments = null
);
