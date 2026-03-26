using PMS.Domain.Entities;

namespace PMS.Domain.Tests.Entities;

public class KeyResultTests
{
    [Fact]
    public void Progress_percentage_calculated_correctly()
    {
        var kr = new KeyResult { Title = "Revenue", TargetValue = 200, CurrentValue = 50, GoalId = Guid.NewGuid() };
        Assert.Equal(25, kr.ProgressPercentage);
    }

    [Fact]
    public void Progress_capped_at_100_percent()
    {
        var kr = new KeyResult { Title = "Sales", TargetValue = 10, CurrentValue = 15, GoalId = Guid.NewGuid() };
        Assert.Equal(100, kr.ProgressPercentage);
    }

    [Fact]
    public void Zero_target_returns_zero_progress()
    {
        var kr = new KeyResult { Title = "N/A", TargetValue = 0, CurrentValue = 5, GoalId = Guid.NewGuid() };
        Assert.Equal(0, kr.ProgressPercentage);
    }

    [Fact]
    public void Boolean_KR_progress_is_100_when_current_ge_1()
    {
        var kr = new KeyResult
        {
            Title = "Done",
            Unit = PMS.Domain.Enums.KeyResultUnit.Boolean,
            TargetValue = 1,
            CurrentValue = 1,
            GoalId = Guid.NewGuid()
        };
        Assert.Equal(100, kr.ProgressPercentage);
    }

    [Fact]
    public void Boolean_KR_progress_is_0_when_current_is_0()
    {
        var kr = new KeyResult
        {
            Title = "Not Done",
            Unit = PMS.Domain.Enums.KeyResultUnit.Boolean,
            TargetValue = 1,
            CurrentValue = 0,
            GoalId = Guid.NewGuid()
        };
        Assert.Equal(0, kr.ProgressPercentage);
    }

    [Fact]
    public void Boolean_KR_progress_ignores_target_value()
    {
        var kr = new KeyResult
        {
            Title = "Done",
            Unit = PMS.Domain.Enums.KeyResultUnit.Boolean,
            TargetValue = 5,
            CurrentValue = 1,
            GoalId = Guid.NewGuid()
        };
        Assert.Equal(100, kr.ProgressPercentage);
    }
}
