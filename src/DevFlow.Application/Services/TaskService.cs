using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Tasks;
using DevFlow.Application.Interfaces;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace DevFlow.Application.Services;

/// <summary>
/// Application service managing DevFlow tasks, filtering, and status transitions.
/// </summary>
public class TaskService(
    ITaskRepository taskRepository,
    IProjectRepository projectRepository,
    ILogger<TaskService> logger) : ITaskService
{
    public async Task<PagedResult<WorkTaskDto>> GetTasksAsync(
        TaskFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        query.Page = Math.Max(1, query.Page);
        query.PageSize = Math.Clamp(query.PageSize, 1, 100);

        var paged = await taskRepository.GetFilteredAsync(query, cancellationToken);
        var items = paged.Items.Select(MapToDto).ToList();

        return new PagedResult<WorkTaskDto>(items, paged.TotalCount, paged.Page, paged.PageSize);
    }

    public async Task<WorkTaskDto> GetTaskByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Task with ID '{id}' was not found.");

        return MapToDto(task);
    }

    public Task<TaskSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        return taskRepository.GetSummaryAsync(cancellationToken);
    }

    public async Task<WorkTaskDto> CreateTaskAsync(
        CreateWorkTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        await ValidateProjectExistsAsync(request.ProjectId, cancellationToken);

        var now = DateTime.UtcNow;
        var task = new WorkTask
        {
            Id = Guid.NewGuid(),
            Title = request.Title.Trim(),
            Description = NormalizeOptionalText(request.Description),
            Status = request.Status,
            Priority = request.Priority,
            Category = request.Category.Trim(),
            Assignee = NormalizeOptionalText(request.Assignee),
            DueDate = request.DueDate,
            ProjectId = request.ProjectId,
            CreatedAt = now,
            CompletedAt = request.Status == WorkTaskStatus.Completed ? now : null
        };

        await taskRepository.AddAsync(task, cancellationToken);

        logger.LogInformation(
            "Created task {TaskId} ({Title}) with status {Status} and priority {Priority}",
            task.Id, task.Title, task.Status, task.Priority);

        var created = await taskRepository.GetByIdAsync(task.Id, cancellationToken) ?? task;
        return MapToDto(created);
    }

    public async Task<WorkTaskDto> UpdateTaskAsync(
        Guid id,
        UpdateWorkTaskRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Task with ID '{id}' was not found.");

        await ValidateProjectExistsAsync(request.ProjectId, cancellationToken);

        task.Title = request.Title.Trim();
        task.Description = NormalizeOptionalText(request.Description);
        task.Priority = request.Priority;
        task.Category = request.Category.Trim();
        task.Assignee = NormalizeOptionalText(request.Assignee);
        task.DueDate = request.DueDate;
        task.ProjectId = request.ProjectId;
        ApplyStatusTransition(task, request.Status);
        task.UpdatedAt = DateTime.UtcNow;

        await taskRepository.UpdateAsync(task, cancellationToken);

        logger.LogInformation(
            "Updated task {TaskId} ({Title}) with status {Status}",
            task.Id, task.Title, task.Status);

        var updated = await taskRepository.GetByIdAsync(task.Id, cancellationToken) ?? task;
        return MapToDto(updated);
    }

    public async Task<WorkTaskDto> UpdateTaskStatusAsync(
        Guid id,
        UpdateTaskStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Task with ID '{id}' was not found.");

        var previousStatus = task.Status;
        ApplyStatusTransition(task, request.Status);
        task.UpdatedAt = DateTime.UtcNow;

        await taskRepository.UpdateAsync(task, cancellationToken);

        logger.LogInformation(
            "Transitioned task {TaskId} status from {PreviousStatus} to {NewStatus}",
            task.Id, previousStatus, task.Status);

        return MapToDto(task);
    }

    public async Task DeleteTaskAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var task = await taskRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Task with ID '{id}' was not found.");

        await taskRepository.DeleteAsync(task, cancellationToken);

        logger.LogInformation("Deleted task {TaskId} ({Title})", task.Id, task.Title);
    }

    private async Task ValidateProjectExistsAsync(Guid? projectId, CancellationToken cancellationToken)
    {
        if (projectId is null)
        {
            return;
        }

        var exists = await projectRepository.ExistsAsync(projectId.Value, cancellationToken);
        if (!exists)
        {
            throw new NotFoundException($"Project with ID '{projectId.Value}' was not found.");
        }
    }

    private static void ApplyStatusTransition(WorkTask task, WorkTaskStatus newStatus)
    {
        task.Status = newStatus;
        task.CompletedAt = newStatus == WorkTaskStatus.Completed
            ? task.CompletedAt ?? DateTime.UtcNow
            : null;
    }

    private static string? NormalizeOptionalText(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static WorkTaskDto MapToDto(WorkTask task) => new(
        task.Id,
        task.Title,
        task.Description,
        task.Status,
        task.Priority,
        task.Category,
        task.Assignee,
        task.DueDate,
        task.CreatedAt,
        task.UpdatedAt,
        task.CompletedAt,
        task.ProjectId,
        task.Project?.Name,
        task.Project?.ColorHex);
}
