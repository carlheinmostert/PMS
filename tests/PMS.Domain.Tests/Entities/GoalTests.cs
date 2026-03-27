using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class GoalTests
{
    /// <summary>
    /// [G6] New goals default to Draft status
    /// </summary>
    [Fact]
    public void G6_New_goal_defaults_to_Draft_status()
    {
        var goal = new Goal { Title = "Ship feature", EmployeeId = Guid.NewGuid() };
        Assert.Equal(GoalStatus.Draft, goal.Status);
    }

    /// <summary>
    /// [G4] Goal progress calculated from key results
    /// </summary>
    [Fact]
    public void G4_Goal_progress_calculated_from_key_results()
    {
        var goal = new Goal { Title = "Q1 Targets", EmployeeId = Guid.NewGuid() };
        goal.KeyResults.Add(new KeyResult { Title = "KR1", TargetValue = 100, CurrentValue = 50, GoalId = goal.Id });
        goal.KeyResults.Add(new KeyResult { Title = "KR2", TargetValue = 100, CurrentValue = 100, GoalId = goal.Id });

        Assert.Equal(75, goal.CalculatedProgress);
    }

    /// <summary>
    /// [G4] Manual progress used when no key results
    /// </summary>
    [Fact]
    public void G4_Goal_with_no_key_results_uses_manual_progress()
    {
        var goal = new Goal { Title = "Learn C#", EmployeeId = Guid.NewGuid(), ManualProgress = 40 };
        Assert.Equal(40, goal.CalculatedProgress);
    }

    /// <summary>
    /// [INTERNAL] Goals default to Individual type
    /// </summary>
    [Fact]
    public void Goal_defaults_to_Individual_type()
    {
        var goal = new Goal { Title = "Test", EmployeeId = Guid.NewGuid() };
        Assert.Equal(GoalType.Individual, goal.Type);
    }
}
