using TeamTask.Api.DTOs.WorkItems;
using TeamTask.Api.Entities;

namespace TeamTask.Api.Interfaces;

public interface IWorkItemService
{
    public Task<List<WorkItemResponseDto>> GetAllAsync();
    public Task<WorkItemResponseDto> GetByIdAsync(int id);
    public Task<WorkItemResponseDto> CreateAsync(CreateWorkItemDto dto);
    public Task<WorkItemResponseDto> UpdateAsync(int id, UpdateWorkItemDto dto);
    public Task DeleteAsync(int id);
}