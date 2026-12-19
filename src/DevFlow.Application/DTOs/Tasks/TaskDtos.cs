using System.ComponentModel.DataAnnotations;
using DevFlow.Domain.Enums;

namespace DevFlow.Application.DTOs.Tasks;

public sealed record WorkTaskDto(
    Guid Id,
    string Title,
    string? Description,
    WorkTaskStatus Status,
    TaskPriority Priority,
    string Category,
    string? Assignee,
    DateTime? DueDate,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateTime? CompletedAt,
    Guid? ProjectId,
    string? ProjectName,
    string? ProjectColorHex);

public sealed class CreateWorkTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Title must be between 2 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
    public string? Description { get; set; }

    public WorkTaskStatus Status { get; set; } = WorkTaskStatus.Todo;

    public TaskPriority Priority { get; set; } = TaskPriority.Medium;

    [Required(ErrorMessage = "Category is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category must be between 2 and 100 characters.")]
    public string Category { get; set; } = "General";

    [StringLength(150, ErrorMessage = "Assignee cannot exceed 150 characters.")]
    public string? Assignee { get; set; }

    public DateTime? DueDate { get; set; }

    public Guid? ProjectId { get; set; }
}

public sealed class UpdateWorkTaskRequest
{
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "Title must be between 2 and 200 characters.")]
    public string Title { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description cannot exceed 2000 characters.")]
    public string? Description { get; set; }

    public WorkTaskStatus Status { get; set; }

    public TaskPriority Priority { get; set; }

    [Required(ErrorMessage = "Category is required.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Category must be between 2 and 100 characters.")]
    public string Category { get; set; } = "General";

    [StringLength(150, ErrorMessage = "Assignee cannot exceed 150 characters.")]
    public string? Assignee { get; set; }

    public DateTime? DueDate { get; set; }

    public Guid? ProjectId { get; set; }
}

public sealed class UpdateTaskStatusRequest
{
    [Required]
    [EnumDataType(typeof(WorkTaskStatus), ErrorMessage = "Invalid task status.")]
    public WorkTaskStatus Status { get; set; }
}

public sealed class TaskFilterQuery
{
    public string? Search { get; set; }
    public WorkTaskStatus? Status { get; set; }
    public TaskPriority? Priority { get; set; }
    public string? Category { get; set; }
    public string? Assignee { get; set; }
    public Guid? ProjectId { get; set; }
    public bool? OverdueOnly { get; set; }
    public string SortBy { get; set; } = "createdAt";
    public bool SortDescending { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}

public sealed record TaskSummaryDto(
    int TotalTasks,
    int TodoCount,
    int InProgressCount,
    int InReviewCount,
    int CompletedCount,
    int OverdueCount,
    int HighOrCriticalCount);
