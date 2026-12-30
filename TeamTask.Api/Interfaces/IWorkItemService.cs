using TeamTask.Api.DTOs;
using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Entities;

namespace TeamTask.Api.Interfaces;

public interface IWorkItemService
{
    Task<List<WorkItemResponseDto>> GetAllAsync(WorkItemQueryDto query);
    public Task<WorkItemResponseDto> GetByIdAsync(int id);
    public Task<WorkItemResponseDto> CreateAsync(CreateWorkItemDto dto);
    public Task<WorkItemResponseDto> UpdateAsync(int id, UpdateWorkItemDto dto);
    public Task DeleteAsync(int id);
    Task<WorkItemResponseDto> UpdateStatusAsync(
        int id, UpdateWorkItemStatusDto dto);
    Task<List<StatusHistoryResponseDto>> GetStatusHistoryAsync(int workItemId);
}