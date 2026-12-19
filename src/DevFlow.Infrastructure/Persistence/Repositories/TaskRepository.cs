using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Tasks;
using DevFlow.Application.Interfaces;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Infrastructure.Persistence.Repositories;

/// <summary>
/// Entity Framework Core repository for <see cref="WorkTask"/> persistence and querying.
/// </summary>
public class TaskRepository(DevFlowDbContext dbContext) : ITaskRepository
{
    public async Task<PagedResult<WorkTask>> GetFilteredAsync(
        TaskFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        IQueryable<WorkTask> tasks = dbContext.WorkTasks
            .AsNoTracking()
            .Include(t => t.Project);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            tasks = tasks.Where(t =>
                t.Title.Contains(term) ||
                (t.Description != null && t.Description.Contains(term)) ||
                t.Category.Contains(term) ||
                (t.Assignee != null && t.Assignee.Contains(term)));
        }

        if (query.Status.HasValue)
        {
            tasks = tasks.Where(t => t.Status == query.Status.Value);
        }

        if (query.Priority.HasValue)
        {
            tasks = tasks.Where(t => t.Priority == query.Priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Category))
        {
            var category = query.Category.Trim();
            tasks = tasks.Where(t => t.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(query.Assignee))
        {
            var assignee = query.Assignee.Trim();
            tasks = tasks.Where(t => t.Assignee != null && t.Assignee == assignee);
        }

        if (query.ProjectId.HasValue)
        {
            tasks = tasks.Where(t => t.ProjectId == query.ProjectId.Value);
        }

        if (query.OverdueOnly == true)
        {
            var now = DateTime.UtcNow;
            tasks = tasks.Where(t =>
                t.DueDate != null &&
                t.DueDate < now &&
                t.Status != WorkTaskStatus.Completed);
        }

        var totalCount = await tasks.CountAsync(cancellationToken);

        tasks = ApplySorting(tasks, query.SortBy, query.SortDescending);

        var items = await tasks
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<WorkTask>(items, totalCount, query.Page, query.PageSize);
    }

    public Task<WorkTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.WorkTasks
            .Include(t => t.Project)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<TaskSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var all = dbContext.WorkTasks.AsNoTracking();

        var total = await all.CountAsync(cancellationToken);
        var todo = await all.CountAsync(t => t.Status == WorkTaskStatus.Todo, cancellationToken);
        var inProgress = await all.CountAsync(t => t.Status == WorkTaskStatus.InProgress, cancellationToken);
        var inReview = await all.CountAsync(t => t.Status == WorkTaskStatus.InReview, cancellationToken);
        var completed = await all.CountAsync(t => t.Status == WorkTaskStatus.Completed, cancellationToken);
        var overdue = await all.CountAsync(
            t => t.DueDate != null && t.DueDate < now && t.Status != WorkTaskStatus.Completed,
            cancellationToken);
        var highOrCritical = await all.CountAsync(
            t => (t.Priority == TaskPriority.High || t.Priority == TaskPriority.Critical) &&
                 t.Status != WorkTaskStatus.Completed,
            cancellationToken);

        return new TaskSummaryDto(total, todo, inProgress, inReview, completed, overdue, highOrCritical);
    }

    public async Task AddAsync(WorkTask task, CancellationToken cancellationToken = default)
    {
        await dbContext.WorkTasks.AddAsync(task, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(WorkTask task, CancellationToken cancellationToken = default)
    {
        dbContext.WorkTasks.Update(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(WorkTask task, CancellationToken cancellationToken = default)
    {
        dbContext.WorkTasks.Remove(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static IQueryable<WorkTask> ApplySorting(
        IQueryable<WorkTask> query,
        string sortBy,
        bool sortDescending)
    {
        return (sortBy.Trim().ToLowerInvariant(), sortDescending) switch
        {
            ("title", false) => query.OrderBy(t => t.Title),
            ("title", true) => query.OrderByDescending(t => t.Title),
            ("duedate", false) => query.OrderBy(t => t.DueDate ?? DateTime.MaxValue),
            ("duedate", true) => query.OrderByDescending(t => t.DueDate ?? DateTime.MinValue),
            ("priority", false) => query.OrderBy(t => t.Priority),
            ("priority", true) => query.OrderByDescending(t => t.Priority),
            ("status", false) => query.OrderBy(t => t.Status),
            ("status", true) => query.OrderByDescending(t => t.Status),
            (_, false) => query.OrderBy(t => t.CreatedAt),
            _ => query.OrderByDescending(t => t.CreatedAt)
        };
    }
}
