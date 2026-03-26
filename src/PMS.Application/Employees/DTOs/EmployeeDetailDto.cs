using PMS.Application.Goals.DTOs;
using PMS.Domain.Enums;

namespace PMS.Application.Employees.DTOs;

public record EmployeeDetailDto(
    Guid Id, string FirstName, string LastName, string FullName, string Email,
    string? Title, Role Role, Guid? DepartmentId, Guid? ManagerId,
    string? PhoneNumber, PreferredChannel PreferredChannel, DateTime? HireDate,
    EmployeeStatus Status, string? JobLevel,
    string? DepartmentName, string? ManagerName,
    List<EmployeeSummaryDto> DirectReports,
    int GoalCount,
    List<GoalSummaryDto> Goals,
    bool HasPinSetup = false,
    int PinFailedAttempts = 0,
    bool IsPinLocked = false,
    DateTime? PinLockedUntil = null
);

public record EmployeeSummaryDto(Guid Id, string FullName, string? Title = null);
