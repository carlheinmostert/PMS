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
}
