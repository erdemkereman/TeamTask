using TeamTask.Api.DTOs;
using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Entities;
using TeamTask.Api.Enums;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Services;

public class WorkItemService : IWorkItemService
{
    private readonly IWorkItemRepository _workItemRepository;
    private readonly ICurrentUserService _currentUserService;

    public WorkItemService(
        IWorkItemRepository workItemRepository,
        ICurrentUserService currentUserService)
    {
        _workItemRepository = workItemRepository;
        _currentUserService = currentUserService;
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

    public async Task<WorkItemResponseDto> CreateAsync(
        CreateWorkItemDto dto)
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

    public Task<WorkItemResponseDto> UpdateAsync(
        int id, UpdateWorkItemDto dto)
    {
        return _workItemRepository.ExecuteSerializableAsync<WorkItemResponseDto>(async () =>
        {
            WorkItem workItem = await GetWorkItemOrThrowAsync(id);

            await ValidateWorkItemAsync(
                dto.Title,
                dto.Priority,
                dto.DueDate,
                dto.AssignedUserId);

            if (workItem.Status == WorkItemStatus.InProgress &&
                workItem.AssignedUserId != dto.AssignedUserId)
            {
                await ValidateWipLimitAsync(dto.AssignedUserId);
            }

            workItem.Title = dto.Title.Trim();
            workItem.AssignedUserId = dto.AssignedUserId;
            workItem.Priority = dto.Priority;
            workItem.DueDate = dto.DueDate;

            await _workItemRepository.UpdateAsync();

            return await GetByIdAsync(workItem.Id);
        });
    }

    public Task<WorkItemResponseDto> UpdateStatusAsync(
        int id, UpdateWorkItemStatusDto dto)
    {
        return _workItemRepository.ExecuteSerializableAsync<WorkItemResponseDto>(async () =>
        {
            WorkItem workItem = await GetWorkItemOrThrowAsync(id);

            if (_currentUserService.UserId != workItem.AssignedUserId &&
                _currentUserService.Role != Role.Admin)
            {
                throw new UnauthorizedAccessException(
                    "Only the assigned user or an admin can change the status.");
            }

            if (!dto.Status.HasValue ||
                !Enum.IsDefined(dto.Status.Value))
            {
                throw new ArgumentException("Invalid or missing status.");
            }

            WorkItemStatus oldStatus = workItem.Status;
            WorkItemStatus newStatus = dto.Status.Value;

            if (!IsValidStatusTransition(oldStatus, newStatus))
            {
                throw new InvalidOperationException(
                    $"Invalid status transition from {oldStatus} to {newStatus}.");
            }

            if (newStatus == WorkItemStatus.InProgress)
            {
                await ValidateWipLimitAsync(workItem.AssignedUserId);
            }

            if (newStatus == WorkItemStatus.Done &&
                await _workItemRepository.HasIncompleteSubTasksAsync(id))
            {
                throw new InvalidOperationException(
                    "All subtasks must be completed before marking the work item as Done.");
            }

            workItem.Status = newStatus;

            StatusHistory statusHistory = new StatusHistory
            {
                WorkItemId = workItem.Id,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                ChangedByUserId = _currentUserService.UserId,
                ChangedAt = DateTime.UtcNow
            };

            await _workItemRepository.AddStatusHistoryAsync(statusHistory);

            await _workItemRepository.UpdateAsync();

            return MapToResponseDto(workItem);
        });
    }

    public async Task DeleteAsync(int id)
    {
        WorkItem workItem = await GetWorkItemOrThrowAsync(id);

        await _workItemRepository.DeleteAsync(workItem);
    }
    
    public async Task<List<StatusHistoryResponseDto>> GetStatusHistoryAsync(int workItemId)
    {
        await GetWorkItemOrThrowAsync(workItemId);

        var histories = await _workItemRepository
            .GetStatusHistoryAsync(workItemId);

        return histories.Select(x => new StatusHistoryResponseDto
        {
            Id = x.Id,
            WorkItemId = x.WorkItemId,
            OldStatus = x.OldStatus,
            NewStatus = x.NewStatus,
            ChangedByUserId = x.ChangedByUserId,
            ChangedByUsername = x.ChangedByUser.Name,
            ChangedAt = x.ChangedAt
        }).ToList();
    }

    private static bool IsValidStatusTransition(
        WorkItemStatus oldStatus,
        WorkItemStatus newStatus)
    {
        return (oldStatus == WorkItemStatus.ToDo &&
                newStatus == WorkItemStatus.InProgress)
               ||
               (oldStatus == WorkItemStatus.InProgress &&
                newStatus == WorkItemStatus.Done);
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
    private const int MaxInProgressWorkItems = 3;

    private async Task ValidateWipLimitAsync(int userId)
    {
        int activeCount = await _workItemRepository
            .CountInProgressByUserIdAsync(userId);

        if (activeCount >= MaxInProgressWorkItems)
        {
            throw new InvalidOperationException(
                $"User cannot have more than {MaxInProgressWorkItems} in-progress work items.");
        }
    }
}