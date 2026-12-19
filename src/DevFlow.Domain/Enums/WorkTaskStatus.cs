namespace DevFlow.Domain.Enums;

/// <summary>
/// Represents the lifecycle state of a DevFlow task.
/// </summary>
public enum WorkTaskStatus
{
    Todo = 0,
    InProgress = 1,
    InReview = 2,
    Completed = 3
}
