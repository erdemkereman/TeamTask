using TeamTask.Api.Enums;

namespace TeamTask.Api.DTOs.WorkItems;

public class UpdateWorkItemStatusDto
{
    public WorkItemStatus? Status { get; set; }
}