using TeamTask.Api.Enums;

namespace TeamTask.Api.Entities;

public class WorkItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int AssignedUserId { get; set; }
    public User AssignedUser { get; set; } = null!;
    public Priority Priority { get; set; }
    public DateTime DueDate { get; set; }
    public WorkItemStatus Status { get; set; } = WorkItemStatus.ToDo;
    
    public ICollection<SubTask> SubTasks { get; set; } = new List<SubTask>();
    public ICollection<StatusHistory> StatusHistories { get; set; } = new List<StatusHistory>();
}