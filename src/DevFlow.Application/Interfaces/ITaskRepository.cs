using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Tasks;
using DevFlow.Domain.Entities;

namespace DevFlow.Application.Interfaces;

public interface ITaskRepository
{
    Task<PagedResult<WorkTask>> GetFilteredAsync(TaskFilterQuery query, CancellationToken cancellationToken = default);
    Task<WorkTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<TaskSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
    Task AddAsync(WorkTask task, CancellationToken cancellationToken = default);
    Task UpdateAsync(WorkTask task, CancellationToken cancellationToken = default);
    Task DeleteAsync(WorkTask task, CancellationToken cancellationToken = default);
}
