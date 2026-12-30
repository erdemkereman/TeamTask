using TeamTask.Api.Enums;

namespace TeamTask.Api.DTOs.WorkItems;

public class WorkItemQueryDto
{
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public WorkItemStatus? Status { get; set; }
    public int? AssignedUserId { get; set; }
}