using PMS.Domain.Enums;

namespace PMS.Application.Goals.DTOs;

public record KeyResultDto(
    Guid Id,
    string Title,
    KeyResultUnit Unit,
    KeyResultStatus Status,
    decimal TargetValue,
    decimal CurrentValue,
    int ProgressPercentage
);

public record CreateKeyResultDto
{
    public required string Title { get; init; }
    public KeyResultUnit Unit { get; init; } = KeyResultUnit.Percentage;
    public decimal TargetValue { get; init; }
}
