using Microsoft.EntityFrameworkCore;
using TeamTask.Api.Entities;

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
    }
    
    public DbSet<User> Users { get; set; }
    public DbSet<WorkItem> WorkItems { get; set; }
    public DbSet<SubTask> SubTasks { get; set; }
    public DbSet<StatusHistory> StatusHistories { get; set; }
    
   
}