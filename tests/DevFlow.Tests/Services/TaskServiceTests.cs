using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Tasks;
using DevFlow.Application.Interfaces;
using DevFlow.Application.Services;
using DevFlow.Domain.Entities;
using DevFlow.Domain.Enums;
using Microsoft.Extensions.Logging;
using Moq;

namespace DevFlow.Tests.Services;

public class TaskServiceTests
{
    private readonly Mock<ITaskRepository> _taskRepoMock = new();
    private readonly Mock<IProjectRepository> _projectRepoMock = new();
    private readonly Mock<ILogger<TaskService>> _loggerMock = new();
    private readonly TaskService _sut;

    public TaskServiceTests()
    {
        _sut = new TaskService(_taskRepoMock.Object, _projectRepoMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task CreateTaskAsync_ValidRequest_TrimsFieldsAndPersists()
    {
        var request = new CreateWorkTaskRequest
        {
            Title = "  Build CI pipeline  ",
            Description = "  Configure automated checks  ",
            Status = WorkTaskStatus.Todo,
            Priority = TaskPriority.High,
            Category = "  DevOps  ",
            Assignee = "  Alex Morgan  "
        };

        _taskRepoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkTask?)null);

        var result = await _sut.CreateTaskAsync(request);

        Assert.Equal("Build CI pipeline", result.Title);
        Assert.Equal("Configure automated checks", result.Description);
        Assert.Equal("DevOps", result.Category);
        Assert.Equal("Alex Morgan", result.Assignee);
        Assert.Equal(TaskPriority.High, result.Priority);
        Assert.Null(result.CompletedAt);

        _taskRepoMock.Verify(r => r.AddAsync(It.IsAny<WorkTask>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateTaskAsync_WithCompletedStatus_SetsCompletedAt()
    {
        var request = new CreateWorkTaskRequest
        {
            Title = "Pre-completed task",
            Status = WorkTaskStatus.Completed,
            Priority = TaskPriority.Low,
            Category = "General"
        };

        var result = await _sut.CreateTaskAsync(request);

        Assert.Equal(WorkTaskStatus.Completed, result.Status);
        Assert.NotNull(result.CompletedAt);
    }

    [Fact]
    public async Task CreateTaskAsync_WithMissingProject_ThrowsNotFoundException()
    {
        var missingProjectId = Guid.NewGuid();
        _projectRepoMock
            .Setup(r => r.ExistsAsync(missingProjectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var request = new CreateWorkTaskRequest
        {
            Title = "Orphan task",
            Category = "Engineering",
            ProjectId = missingProjectId
        };

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateTaskAsync(request));
    }

    [Fact]
    public async Task GetTaskByIdAsync_WhenMissing_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _taskRepoMock
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((WorkTask?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetTaskByIdAsync(id));
    }

    [Fact]
    public async Task UpdateTaskStatusAsync_ToCompletedAndBackToInProgress_UpdatesCompletedAt()
    {
        var task = new WorkTask
        {
            Id = Guid.NewGuid(),
            Title = "Deploy service",
            Status = WorkTaskStatus.InProgress,
            Priority = TaskPriority.High,
            Category = "Operations"
        };

        _taskRepoMock
            .Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        var completed = await _sut.UpdateTaskStatusAsync(
            task.Id,
            new UpdateTaskStatusRequest { Status = WorkTaskStatus.Completed });

        Assert.Equal(WorkTaskStatus.Completed, completed.Status);
        Assert.NotNull(completed.CompletedAt);
        Assert.NotNull(completed.UpdatedAt);

        var reopened = await _sut.UpdateTaskStatusAsync(
            task.Id,
            new UpdateTaskStatusRequest { Status = WorkTaskStatus.InProgress });

        Assert.Equal(WorkTaskStatus.InProgress, reopened.Status);
        Assert.Null(reopened.CompletedAt);
    }

    [Fact]
    public async Task GetTasksAsync_ClampsInvalidPageAndPageSize()
    {
        TaskFilterQuery? capturedQuery = null;
        _taskRepoMock
            .Setup(r => r.GetFilteredAsync(It.IsAny<TaskFilterQuery>(), It.IsAny<CancellationToken>()))
            .Callback<TaskFilterQuery, CancellationToken>((q, _) => capturedQuery = q)
            .ReturnsAsync(new PagedResult<WorkTask>([], 0, 1, 100));

        await _sut.GetTasksAsync(new TaskFilterQuery { Page = -3, PageSize = 500 });

        Assert.NotNull(capturedQuery);
        Assert.Equal(1, capturedQuery!.Page);
        Assert.Equal(100, capturedQuery.PageSize);
    }

    [Fact]
    public async Task DeleteTaskAsync_ExistingTask_CallsRepositoryDelete()
    {
        var task = new WorkTask { Id = Guid.NewGuid(), Title = "Remove me", Category = "General" };
        _taskRepoMock
            .Setup(r => r.GetByIdAsync(task.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(task);

        await _sut.DeleteTaskAsync(task.Id);

        _taskRepoMock.Verify(r => r.DeleteAsync(task, It.IsAny<CancellationToken>()), Times.Once);
    }
}
