namespace DevFlow.Domain.Entities;

/// <summary>
/// Represents a workspace project or initiative that groups related tasks.
/// </summary>
public class Project
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ColorHex { get; set; } = "#4F46E5";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
}
