namespace TeamTask.Api.Entities;

public class SubTask
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;
    public bool IsCompleted { get; set; } = false;
    
    
}