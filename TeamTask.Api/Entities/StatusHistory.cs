using TeamTask.Api.Enums;

namespace TeamTask.Api.Entities;

public class StatusHistory
{
    public int Id { get; set; }
    public int WorkItemId { get; set; }
    public WorkItem WorkItem { get; set; } = null!;
    public int ChangedByUserId { get; set; }
    public User ChangedByUser { get; set; } = null!;
    public WorkItemStatus OldStatus { get; set; }
    public WorkItemStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
}