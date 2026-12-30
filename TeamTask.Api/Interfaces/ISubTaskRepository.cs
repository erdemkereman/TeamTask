using TeamTask.Api.Entities;

namespace TeamTask.Api.Interfaces;

public interface ISubTaskRepository
{
    Task<List<SubTask>> GetByWorkItemIdAsync(int workItemId);

    Task<SubTask?> GetByIdAsync(int workItemId, int subTaskId);

    Task AddAsync(SubTask subTask);

    Task SaveChangesAsync();
}