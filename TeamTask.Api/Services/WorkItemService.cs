using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Entities;
using TeamTask.Api.Enums;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Services;

public class WorkItemService : IWorkItemService
{
    private readonly IWorkItemRepository _workItemRepository;

    public WorkItemService(IWorkItemRepository workItemRepository)
    {
        _workItemRepository = workItemRepository;
    }

    public async Task<List<WorkItemResponseDto>> GetAllAsync(
        WorkItemQueryDto query)
    {
        if (query.PageNumber < 1)
        {
            throw new ArgumentException("Page number must be at least 1.");
        }

        if (query.PageSize < 1 || query.PageSize > 100)
        {
            throw new ArgumentException("Page size must be between 1 and 100.");
        }

        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
        {
            throw new ArgumentException("Invalid status.");
        }

        if (query.AssignedUserId.HasValue && query.AssignedUserId.Value < 1)
        {
            throw new ArgumentException("Invalid assigned user ID.");
        }

        if ((long)(query.PageNumber - 1) * query.PageSize > int.MaxValue)
        {
            throw new ArgumentException("Page number is too large.");
        }

        List<WorkItem> workItems = await _workItemRepository.GetAllAsync(
            query.PageNumber,
            query.PageSize,
            query.Status,
            query.AssignedUserId);

        return workItems.Select(MapToResponseDto).ToList();
    }

    public async Task<WorkItemResponseDto> GetByIdAsync(int id)
    {
        WorkItem workItem = await GetWorkItemOrThrowAsync(id);

        return MapToResponseDto(workItem);
    }

    public async Task<WorkItemResponseDto> CreateAsync(CreateWorkItemDto dto)
    {
        await ValidateWorkItemAsync(
            dto.Title,
            dto.Priority,
            dto.DueDate,
            dto.AssignedUserId);

        WorkItem workItem = new WorkItem
        {
            Title = dto.Title.Trim(),
            AssignedUserId = dto.AssignedUserId,
            Priority = dto.Priority,
            DueDate = dto.DueDate,
            Status = WorkItemStatus.ToDo
        };

        await _workItemRepository.AddAsync(workItem);

        return await GetByIdAsync(workItem.Id);
    }

    public async Task<WorkItemResponseDto> UpdateAsync(
        int id, UpdateWorkItemDto dto)
    {
        WorkItem workItem = await GetWorkItemOrThrowAsync(id);

        await ValidateWorkItemAsync(
            dto.Title,
            dto.Priority,
            dto.DueDate,
            dto.AssignedUserId);

        workItem.Title = dto.Title.Trim();
        workItem.AssignedUserId = dto.AssignedUserId;
        workItem.Priority = dto.Priority;
        workItem.DueDate = dto.DueDate;

        await _workItemRepository.UpdateAsync();

        return await GetByIdAsync(workItem.Id);
    }

    public async Task DeleteAsync(int id)
    {
        WorkItem workItem = await GetWorkItemOrThrowAsync(id);

        await _workItemRepository.DeleteAsync(workItem);
    }

    private async Task<WorkItem> GetWorkItemOrThrowAsync(int id)
    {
        WorkItem? workItem = await _workItemRepository.GetByIdAsync(id);

        if (workItem == null)
        {
            throw new KeyNotFoundException(
                $"WorkItem with ID {id} was not found.");
        }

        return workItem;
    }

    private async Task ValidateWorkItemAsync(
        string title,
        Priority priority,
        DateTime dueDate,
        int assignedUserId)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be empty.");
        }

        if (!Enum.IsDefined(priority))
        {
            throw new ArgumentException("Invalid priority.");
        }

        if (dueDate == default)
        {
            throw new ArgumentException("Due date is required.");
        }

        if (!await _workItemRepository.UserExistsAsync(assignedUserId))
        {
            throw new ArgumentException("Assigned user does not exist.");
        }
    }

    private static WorkItemResponseDto MapToResponseDto(WorkItem workItem)
    {
        return new WorkItemResponseDto
        {
            Id = workItem.Id,
            Title = workItem.Title,
            AssignedUserId = workItem.AssignedUserId,
            AssignedUsername = workItem.AssignedUser.Name,
            Priority = workItem.Priority,
            DueDate = workItem.DueDate,
            Status = workItem.Status
        };
    }
}