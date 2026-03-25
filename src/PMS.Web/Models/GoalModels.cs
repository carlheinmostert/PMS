namespace PMS.Web.Models;

public class GoalSummaryModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string Status { get; set; } = "";
}

public class GoalDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string Status { get; set; } = "";
    public string Type { get; set; } = "";
    public int Progress { get; set; }
    public DateTime? DueDate { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public int KeyResultCount { get; set; }
}

public class GoalDetailDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string Status { get; set; } = "";
    public string Type { get; set; } = "";
    public int Weight { get; set; }
    public int Progress { get; set; }
    public DateTime? DueDate { get; set; }
    public Guid EmployeeId { get; set; }
    public string EmployeeName { get; set; } = "";
    public List<KeyResultDto> KeyResults { get; set; } = [];
    public Guid? ParentGoalId { get; set; }
    public string? ParentGoalTitle { get; set; }
    public List<GoalSummaryModel> ChildGoals { get; set; } = [];
}

public class KeyResultDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string Unit { get; set; } = "";
    public string Status { get; set; } = "";
    public decimal TargetValue { get; set; }
    public decimal CurrentValue { get; set; }
    public int ProgressPercentage { get; set; }
}

public class CreateKeyResultModel
{
    public string Title { get; set; } = "";
    public string Unit { get; set; } = "Percentage";
    public decimal TargetValue { get; set; } = 100;
}
