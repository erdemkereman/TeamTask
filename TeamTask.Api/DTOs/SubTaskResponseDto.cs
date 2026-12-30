namespace TeamTask.Api.DTOs.WorkItems;

public class SubTaskResponseDto
{
    public int Id { get; set; }
    public int WorkItemId { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
}