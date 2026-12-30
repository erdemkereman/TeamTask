using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Data;
using TeamTask.Api.Entities;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Repositories;

public class WorkItemRepository:IWorkItemRepository
{
    private readonly AppDbContext _dbContext;
    public WorkItemRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<List<WorkItem>> GetAllAsync()
    {
        List<WorkItem> workItems = await _dbContext.WorkItems
            .AsNoTracking()
            .Include(x => x.AssignedUser)
            .ToListAsync();
        
        return workItems;
    }

    public async Task<WorkItem?> GetByIdAsync(int id)
    {
        WorkItem? workItem = await _dbContext.WorkItems
            .Include(x => x.AssignedUser)
            .FirstOrDefaultAsync(x => x.Id == id);
        return workItem;
    }

    public async Task AddAsync(WorkItem workItem)
    {
        await _dbContext.WorkItems.AddAsync(workItem);
        await _dbContext.SaveChangesAsync();
    }

    public async Task UpdateAsync()
    {
       await _dbContext.SaveChangesAsync();
    }

    public Task DeleteAsync(WorkItem workItem)
    {
        _dbContext.WorkItems.Remove(workItem);
        return _dbContext.SaveChangesAsync();
    }

    public Task<bool> UserExistsAsync(int userId)
    {
       return _dbContext.Users.AnyAsync(x=>x.Id==userId);
    }
}