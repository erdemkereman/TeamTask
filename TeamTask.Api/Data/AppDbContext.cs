using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Entities;
using TeamTask.Api.Enums;

namespace TeamTask.Api.Data;

public class AppDbContext:DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options):base(options)
    {}

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WorkItem>()
            .HasOne(w => w.AssignedUser)
            .WithMany(u => u.WorkItems)
            .HasForeignKey(w => w.AssignedUserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        modelBuilder.Entity<SubTask>()
            .HasOne(w => w.WorkItem)
            .WithMany(w => w.SubTasks)
            .HasForeignKey(w => w.WorkItemId)
            .OnDelete(DeleteBehavior.Cascade);
        
        modelBuilder.Entity<StatusHistory>()
            .HasOne(w => w.WorkItem)
            .WithMany(w => w.StatusHistories)
            .HasForeignKey(w => w.WorkItemId)
            .OnDelete(DeleteBehavior.Cascade);
        
        modelBuilder.Entity<StatusHistory>()
            .HasOne(w=>w.ChangedByUser)
            .WithMany()
            .HasForeignKey(w=>w.ChangedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        
        // Cover the per-user workload counts and WIP checks.
        modelBuilder.Entity<WorkItem>()
            .HasIndex(w => new { w.AssignedUserId, w.Status, w.DueDate });

        // Support the recent-completions range filter and start lookup per task.
        modelBuilder.Entity<StatusHistory>()
            .HasIndex(h => new { h.OldStatus, h.NewStatus, h.ChangedAt, h.WorkItemId });

        modelBuilder.Entity<StatusHistory>()
            .HasIndex(h => new { h.WorkItemId, h.OldStatus, h.NewStatus, h.ChangedAt });

        modelBuilder.Entity<User>().HasData(
            new User { Id = 1, Name = "Ayşe", Role = Role.Admin },
            new User { Id = 2, Name = "Mehmet", Role = Role.Member },
            new User { Id = 3, Name = "Zeynep", Role = Role.Member },
            new User { Id = 4, Name = "Can", Role = Role.Member }
        );
    }
    
    public DbSet<User> Users { get; set; }
    public DbSet<WorkItem> WorkItems { get; set; }
    public DbSet<SubTask> SubTasks { get; set; }
    public DbSet<StatusHistory> StatusHistories { get; set; }
    
   
}