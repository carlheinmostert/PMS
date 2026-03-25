namespace PMS.Application.Sync.DTOs;

public record ImportEmployeeDto(
    string? SageEmployeeId,
    Guid? Id,
    string? FirstName,
    string? LastName,
    string? Email,
    string? Title,
    string? JobLevel,
    DateTime? HireDate,
    string? DepartmentName,
    string? ManagerEmail,
    string? Role,
    string? PhoneNumber,
    string? PreferredChannel,
    string? Status
);
