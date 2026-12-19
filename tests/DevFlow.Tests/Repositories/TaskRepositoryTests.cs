using DevFlow.Application.DTOs.Tasks;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using DevFlow.Infrastructure.Persistence;
using DevFlow.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Tests.Repositories;

public class TaskRepositoryTests
{
    private static DevFlowDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<DevFlowDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new DevFlowDbContext(options);
    }

    [Fact]
    public async Task GetFilteredAsync_FiltersBySearchStatusPriorityAndAssignee()
    {
        await using var db = CreateDbContext();
        var repo = new TaskRepository(db);

        db.WorkTasks.AddRange(
            new WorkTask
            {
                Id = Guid.NewGuid(),
                Title = "API Gateway Setup",
                Status = WorkTaskStatus.InProgress,
                Priority = TaskPriority.High,
                Category = "Engineering",
                Assignee = "Alex Morgan",
                CreatedAt = DateTime.UtcNow.AddHours(-3)
            },
            new WorkTask
            {
                Id = Guid.NewGuid(),
                Title = "API Docs Update",
                Status = WorkTaskStatus.Completed,
                Priority = TaskPriority.Low,
                Category = "Product",
                Assignee = "Sam Lee",
                CreatedAt = DateTime.UtcNow.AddHours(-2)
            },
            new WorkTask
            {
                Id = Guid.NewGuid(),
                Title = "Design System Audit",
                Status = WorkTaskStatus.InProgress,
                Priority = TaskPriority.High,
                Category = "Design",
                Assignee = "Alex Morgan",
                CreatedAt = DateTime.UtcNow.AddHours(-1)
            });
        await db.SaveChangesAsync();

        var result = await repo.GetFilteredAsync(new TaskFilterQuery
        {
            Search = "API",
            Status = WorkTaskStatus.InProgress,
            Priority = TaskPriority.High,
            Assignee = "Alex Morgan"
        });

        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("API Gateway Setup", result.Items[0].Title);
    }

    [Fact]
    public async Task GetFilteredAsync_SupportsSortingAndPagination()
    {
        await using var db = CreateDbContext();
        var repo = new TaskRepository(db);

        db.WorkTasks.AddRange(
            new WorkTask { Id = Guid.NewGuid(), Title = "Charlie", Category = "General" },
            new WorkTask { Id = Guid.NewGuid(), Title = "Alpha", Category = "General" },
            new WorkTask { Id = Guid.NewGuid(), Title = "Bravo", Category = "General" });
        await db.SaveChangesAsync();

        var page1 = await repo.GetFilteredAsync(new TaskFilterQuery
        {
            SortBy = "title",
            SortDescending = false,
            Page = 1,
            PageSize = 2
        });

        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(["Alpha", "Bravo"], page1.Items.Select(t => t.Title).ToArray());
    }

    [Fact]
    public async Task GetFilteredAsync_OverdueOnly_ExcludesCompletedTasks()
    {
        await using var db = CreateDbContext();
        var repo = new TaskRepository(db);

        db.WorkTasks.AddRange(
            new WorkTask
            {
                Id = Guid.NewGuid(),
                Title = "Overdue Active",
                Status = WorkTaskStatus.Todo,
                DueDate = DateTime.UtcNow.AddDays(-2),
                Category = "Ops"
            },
            new WorkTask
            {
                Id = Guid.NewGuid(),
                Title = "Past Due Completed",
                Status = WorkTaskStatus.Completed,
                DueDate = DateTime.UtcNow.AddDays(-2),
                Category = "Ops"
            });
        await db.SaveChangesAsync();

        var result = await repo.GetFilteredAsync(new TaskFilterQuery { OverdueOnly = true });

        Assert.Single(result.Items);
        Assert.Equal("Overdue Active", result.Items[0].Title);
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsAccurateMetricCounts()
    {
        await using var db = CreateDbContext();
        var repo = new TaskRepository(db);

        db.WorkTasks.AddRange(
            new WorkTask { Id = Guid.NewGuid(), Title = "T1", Status = WorkTaskStatus.Todo, Priority = TaskPriority.Critical, DueDate = DateTime.UtcNow.AddDays(-1) },
            new WorkTask { Id = Guid.NewGuid(), Title = "T2", Status = WorkTaskStatus.InProgress, Priority = TaskPriority.High },
            new WorkTask { Id = Guid.NewGuid(), Title = "T3", Status = WorkTaskStatus.InReview, Priority = TaskPriority.Medium },
            new WorkTask { Id = Guid.NewGuid(), Title = "T4", Status = WorkTaskStatus.Completed, Priority = TaskPriority.Critical });
        await db.SaveChangesAsync();

        var summary = await repo.GetSummaryAsync();

        Assert.Equal(4, summary.TotalTasks);
        Assert.Equal(1, summary.TodoCount);
        Assert.Equal(1, summary.InProgressCount);
        Assert.Equal(1, summary.InReviewCount);
        Assert.Equal(1, summary.CompletedCount);
        Assert.Equal(1, summary.OverdueCount);
        Assert.Equal(2, summary.HighOrCriticalCount);
    }
}
