using TeamTask.Api.Enums;

namespace TeamTask.Api.DTOs;

public class StatusHistoryResponseDto
{
    public int Id { get; set; }
    public int WorkItemId { get; set; }
    public WorkItemStatus OldStatus { get; set; }
    public WorkItemStatus NewStatus { get; set; }
    public int ChangedByUserId { get; set; }
    public string ChangedByUsername { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; }
}