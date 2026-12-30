namespace TeamTask.Api.Data.ReadModels;

// Read-only query result, not a database entity.
public class WorkloadSummary
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public int OpenTaskCount { get; set; }
    public int OverdueTaskCount { get; set; }
    public double? AverageCompletionHours { get; set; }
}
