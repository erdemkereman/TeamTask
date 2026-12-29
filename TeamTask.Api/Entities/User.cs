using TeamTask.Api.Enums;

namespace TeamTask.Api.Entities;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; }
    public Role Role { get; set; }
    
    public ICollection<WorkItem> WorkItems { get; set; } = new List<WorkItem>();
}