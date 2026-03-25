namespace PMS.Web.Models;

public class SyncHistoryDto
{
    public Guid Id { get; set; }
    public DateTime SyncedAt { get; set; }
    public string Status { get; set; } = "";
    public string? TriggeredByName { get; set; }
    public int EmployeesCreated { get; set; }
    public int EmployeesUpdated { get; set; }
    public int EmployeesDeactivated { get; set; }
    public int DepartmentsCreated { get; set; }
    public int DepartmentsUpdated { get; set; }
    public List<string>? Errors { get; set; }
}

public class PagedSyncResult<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}
