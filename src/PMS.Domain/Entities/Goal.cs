using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class Goal : BaseEntity
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public GoalStatus Status { get; set; } = GoalStatus.Draft;
    public GoalType Type { get; set; } = GoalType.Individual;
    public int Weight { get; set; } = 100;
    public int ManualProgress { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public Guid? ParentGoalId { get; set; }
    public Goal? ParentGoal { get; set; }
    public ICollection<Goal> ChildGoals { get; set; } = [];

    public ICollection<KeyResult> KeyResults { get; set; } = [];

    public int CalculatedProgress =>
        KeyResults.Count > 0
            ? (int)KeyResults.Average(kr => kr.ProgressPercentage)
            : ManualProgress;
}
