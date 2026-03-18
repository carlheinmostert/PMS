using PMS.Domain.Enums;

namespace PMS.Application.Goals.DTOs;

public record GoalDetailDto(
    Guid Id,
    string Title,
    string? Description,
    GoalStatus Status,
    GoalType Type,
    int Weight,
    int Progress,
    DateTime? DueDate,
    Guid EmployeeId,
    string EmployeeName,
    List<KeyResultDto> KeyResults
);
