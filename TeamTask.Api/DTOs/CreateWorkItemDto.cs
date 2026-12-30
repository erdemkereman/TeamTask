using TeamTask.Api.Enums;

namespace TeamTask.Api.DTOs.WorkItems;

public class CreateWorkItemDto
{
    public string Title { get; set; } = string.Empty;
    public int AssignedUserId { get; set; }
    public Priority Priority { get; set; }
    public DateTime DueDate { get; set; }
}