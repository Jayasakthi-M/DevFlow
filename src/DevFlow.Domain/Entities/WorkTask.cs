using DevFlow.Domain.Enums;

namespace DevFlow.Domain.Entities;

/// <summary>
/// Represents an individual work item tracked within DevFlow.
/// </summary>
public class WorkTask
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Todo;
    public TaskPriority Priority { get; set; } = TaskPriority.Medium;
    public string Category { get; set; } = "General";
    public string? Assignee { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public Guid? ProjectId { get; set; }
    public Project? Project { get; set; }
}
