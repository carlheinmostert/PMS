using PMS.Domain.Enums;

namespace PMS.Application.Goals.DTOs;

public record GoalDto(
    Guid Id,
    string Title,
    GoalStatus Status,
    GoalType Type,
    int Progress,
    DateTime? DueDate,
    Guid EmployeeId,
    string EmployeeName,
    int KeyResultCount
);
