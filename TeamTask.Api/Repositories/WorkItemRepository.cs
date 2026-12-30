using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Exceptions;
using TeamTask.Api.Data;
using TeamTask.Api.Entities;
using TeamTask.Api.Enums;
using TeamTask.Api.Interfaces;

namespace TeamTask.Api.Repositories;

public class WorkItemRepository:IWorkItemRepository
{
    private readonly AppDbContext _dbContext;
    public WorkItemRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    
    public async Task<T> ExecuteSerializableAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            await using var transaction = await _dbContext.Database
                .BeginTransactionAsync(IsolationLevel.Serializable);

            T result = await operation();

            await transaction.CommitAsync();
            return result;
        }
        catch (Exception exception) when (IsConcurrencyConflict(exception))
        {
            throw new ConcurrencyConflictException(
                "A concurrent operation conflicted with this request. Retry the operation.",
                exception);
        }
    }

    private static bool IsConcurrencyConflict(Exception exception)
    {
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 } ||
                current is DbUpdateConcurrencyException)
            {
                return true;
            }
        }

        return false;
    }

    public async Task<List<WorkItem>> GetAllAsync(
        int pageNumber,
        int pageSize,
        WorkItemStatus? status,
        int? assignedUserId)
    {
        IQueryable<WorkItem> query = _dbContext.WorkItems
            .AsNoTracking()
            .Include(x => x.AssignedUser);

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        if (assignedUserId.HasValue)
        {
            query = query.Where(x => x.AssignedUserId == assignedUserId.Value);
        }

        return await query
            .OrderBy(x => x.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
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

    public async Task<bool> HasIncompleteSubTasksAsync(int workItemId)
    {
        return await _dbContext.SubTasks
            .AnyAsync(x => x.WorkItemId == workItemId
                           && !x.IsCompleted);
    }

    public async Task AddStatusHistoryAsync(StatusHistory statusHistory)
    {
        await _dbContext.StatusHistories.AddAsync(statusHistory);
    }

    public async Task<int> CountInProgressByUserIdAsync(int userId)
    {
        return await _dbContext.WorkItems
            .CountAsync(x => x.AssignedUserId == userId &&
                             x.Status == WorkItemStatus.InProgress);
    }
    public async Task<List<StatusHistory>> GetStatusHistoryAsync(int workItemId)
    {
        return await _dbContext.StatusHistories
            .AsNoTracking()
            .Include(x => x.ChangedByUser)
            .Where(x => x.WorkItemId == workItemId)
            .OrderBy(x => x.ChangedAt)
            .ThenBy(x => x.Id)
            .ToListAsync();
    }
}