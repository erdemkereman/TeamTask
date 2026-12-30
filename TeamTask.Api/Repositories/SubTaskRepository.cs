using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using TeamTask.Api.Entities;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Repositories;

public class SubTaskRepository : ISubTaskRepository
{
    private readonly AppDbContext _dbContext;

    public SubTaskRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<List<SubTask>> GetByWorkItemIdAsync(int workItemId)
    {
        return await _dbContext.SubTasks
            .AsNoTracking()
            .Where(x => x.WorkItemId == workItemId)
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    public async Task<SubTask?> GetByIdAsync(int workItemId, int subTaskId)
    {
        return await _dbContext.SubTasks
            .FirstOrDefaultAsync(x =>
                x.WorkItemId == workItemId &&
                x.Id == subTaskId);
    }

    public async Task AddAsync(SubTask subTask)
    {
        await _dbContext.SubTasks.AddAsync(subTask);
        await _dbContext.SaveChangesAsync();
    }

    public Task SaveChangesAsync()
    {
        return _dbContext.SaveChangesAsync();
    }
}