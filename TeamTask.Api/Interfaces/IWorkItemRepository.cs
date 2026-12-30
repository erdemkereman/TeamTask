using TeamTask.Api.Entities;

namespace TeamTask.Api.Interfaces;

public interface IWorkItemRepository
{
    public Task<List<WorkItem>> GetAllAsync();
    public Task<WorkItem?> GetByIdAsync(int id);
    public Task AddAsync(WorkItem workItem);
    public Task UpdateAsync();
    public Task DeleteAsync(WorkItem workItem);
    public Task<bool> UserExistsAsync(int userId);
}