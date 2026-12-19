using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Tasks;

namespace DevFlow.Application.Interfaces;

public interface ITaskService
{
    Task<PagedResult<WorkTaskDto>> GetTasksAsync(TaskFilterQuery query, CancellationToken cancellationToken = default);
    Task<WorkTaskDto> GetTaskByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TaskSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task<WorkTaskDto> CreateTaskAsync(CreateWorkTaskRequest request, CancellationToken cancellationToken = default);
    Task<WorkTaskDto> UpdateTaskAsync(Guid id, UpdateWorkTaskRequest request, CancellationToken cancellationToken = default);
    Task<WorkTaskDto> UpdateTaskStatusAsync(Guid id, UpdateTaskStatusRequest request, CancellationToken cancellationToken = default);
    Task DeleteTaskAsync(Guid id, CancellationToken cancellationToken = default);
}
