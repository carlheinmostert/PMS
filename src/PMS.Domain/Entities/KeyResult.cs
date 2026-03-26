using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class KeyResult : BaseEntity
{
    public required string Title { get; set; }
    public KeyResultUnit Unit { get; set; } = KeyResultUnit.Percentage;
    public KeyResultStatus Status { get; set; } = KeyResultStatus.OnTrack;
    public decimal TargetValue { get; set; }
    public decimal CurrentValue { get; set; }

    public Guid GoalId { get; set; }
    public Goal? Goal { get; set; }

    public int ProgressPercentage => Unit == KeyResultUnit.Boolean
        ? (CurrentValue >= 1 ? 100 : 0)
        : (TargetValue == 0 ? 0 : (int)Math.Min(100, CurrentValue / TargetValue * 100));
}
