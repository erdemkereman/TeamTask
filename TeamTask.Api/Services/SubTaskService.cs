using TeamTask.Api.DTOs;
using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Entities;
using TeamTask.Api.Enums;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Services;

public class SubTaskService : ISubTaskService
{
    private readonly ISubTaskRepository _subTaskRepository;
    private readonly IWorkItemRepository _workItemRepository;

    public SubTaskService(
        ISubTaskRepository subTaskRepository,
        IWorkItemRepository workItemRepository)
    {
        _subTaskRepository = subTaskRepository;
        _workItemRepository = workItemRepository;
    }

    public async Task<List<SubTaskResponseDto>> GetAllAsync(int workItemId)
    {
        await GetWorkItemOrThrowAsync(workItemId);

        var subTasks = await _subTaskRepository
            .GetByWorkItemIdAsync(workItemId);

        return subTasks.Select(MapToResponseDto).ToList();
    }

    public Task<SubTaskResponseDto> CreateAsync(
        int workItemId, CreateSubTaskDto dto)
    {
        return _workItemRepository.ExecuteSerializableAsync<SubTaskResponseDto>(async () =>
        {
            var workItem = await GetWorkItemOrThrowAsync(workItemId);

            if (string.IsNullOrWhiteSpace(dto.Title))
            {
                throw new ArgumentException("Subtask title cannot be empty.");
            }

            if (workItem.Status == WorkItemStatus.Done)
            {
                throw new InvalidOperationException(
                    "Cannot add a subtask to a completed work item.");
            }

            SubTask subTask = new SubTask
            {
                WorkItemId = workItemId,
                Title = dto.Title.Trim(),
                IsCompleted = false
            };

            await _subTaskRepository.AddAsync(subTask);

            return MapToResponseDto(subTask);
        });
    }

    public async Task<SubTaskResponseDto> CompleteAsync(
        int workItemId, int subTaskId)
    {
        var subTask = await _subTaskRepository
            .GetByIdAsync(workItemId, subTaskId);

        if (subTask == null)
        {
            throw new KeyNotFoundException("Subtask was not found.");
        }

        if (!subTask.IsCompleted)
        {
            subTask.IsCompleted = true;

            await _subTaskRepository.SaveChangesAsync();
        }

        return MapToResponseDto(subTask);
    }

    private async Task<WorkItem> GetWorkItemOrThrowAsync(int workItemId)
    {
        var workItem = await _workItemRepository.GetByIdAsync(workItemId);

        if (workItem == null)
        {
            throw new KeyNotFoundException(
                $"WorkItem with ID {workItemId} was not found.");
        }

        return workItem;
    }

    private static SubTaskResponseDto MapToResponseDto(SubTask subTask)
    {
        return new SubTaskResponseDto
        {
            Id = subTask.Id,
            WorkItemId = subTask.WorkItemId,
            Title = subTask.Title,
            IsCompleted = subTask.IsCompleted
        };
    }
}