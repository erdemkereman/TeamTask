using TeamTask.Api.Entities;
using TeamTask.Api.Enums;

namespace TeamTask.Api.Interfaces;

public interface IWorkItemRepository
{
    Task<List<WorkItem>> GetAllAsync(
        int pageNumber,
        int pageSize,
        WorkItemStatus? status,
        int? assignedUserId);
    Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> operation);
    public Task<WorkItem?> GetByIdAsync(int id);
    public Task AddAsync(WorkItem workItem);
    public Task UpdateAsync();
    public Task DeleteAsync(WorkItem workItem);
    public Task<bool> UserExistsAsync(int userId);
    
    Task<bool> HasIncompleteSubTasksAsync(int workItemId);

    Task AddStatusHistoryAsync(StatusHistory statusHistory);
    Task<int> CountInProgressByUserIdAsync(int userId);
    Task<List<StatusHistory>> GetStatusHistoryAsync(int workItemId);
}