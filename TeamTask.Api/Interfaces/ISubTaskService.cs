

using TeamTask.Api.DTOs.WorkItems;

namespace TeamTask.Api.Interfaces;

public interface ISubTaskService
{
    Task<List<SubTaskResponseDto>> GetAllAsync(int workItemId);

    Task<SubTaskResponseDto> CreateAsync(
        int workItemId, CreateSubTaskDto dto);

    Task<SubTaskResponseDto> CompleteAsync(
        int workItemId, int subTaskId);
}