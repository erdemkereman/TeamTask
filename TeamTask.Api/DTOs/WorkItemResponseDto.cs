using TeamTask.Api.Enums;

namespace TeamTask.Api.DTOs.WorkItems;

public class WorkItemResponseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int AssignedUserId { get; set; }
    public string AssignedUsername { get; set; } = string.Empty;
    public Priority Priority { get; set; }
    public DateTime DueDate { get; set; }
    public WorkItemStatus Status { get; set; }
}
