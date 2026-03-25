namespace PMS.Web.Models;

public class SyncSummaryDto
{
    public int ActiveEmployees { get; set; }
    public int Departments { get; set; }
    public DateTime? LastSyncAt { get; set; }
}
