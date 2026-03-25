using PMS.Domain.Enums;

namespace PMS.Application.Employees.DTOs;

public record EmployeeDto(
    Guid Id, string FirstName, string LastName, string FullName, string Email,
    string? Title, Role Role, Guid? DepartmentId, Guid? ManagerId,
    string? PhoneNumber, PreferredChannel PreferredChannel, DateTime? HireDate,
    EmployeeStatus Status, string? JobLevel, string? DepartmentName, string? ManagerName
);
