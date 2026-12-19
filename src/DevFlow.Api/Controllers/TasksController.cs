using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Tasks;
using DevFlow.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DevFlow.Api.Controllers;

/// <summary>
/// Manages DevFlow work tasks, filtering, and status transitions.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TasksController(ITaskService taskService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<WorkTaskDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<WorkTaskDto>>> GetTasks(
        [FromQuery] TaskFilterQuery query,
        CancellationToken cancellationToken)
    {
        var result = await taskService.GetTasksAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("summary")]
    [ProducesResponseType(typeof(TaskSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TaskSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await taskService.GetSummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(WorkTaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkTaskDto>> GetTaskById(Guid id, CancellationToken cancellationToken)
    {
        var task = await taskService.GetTaskByIdAsync(id, cancellationToken);
        return Ok(task);
    }

    [HttpPost]
    [ProducesResponseType(typeof(WorkTaskDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkTaskDto>> CreateTask(
        [FromBody] CreateWorkTaskRequest request,
        CancellationToken cancellationToken)
    {
        var created = await taskService.CreateTaskAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetTaskById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(WorkTaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WorkTaskDto>> UpdateTask(
        Guid id,
        [FromBody] UpdateWorkTaskRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await taskService.UpdateTaskAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(WorkTaskDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorkTaskDto>> UpdateTaskStatus(
        Guid id,
        [FromBody] UpdateTaskStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await taskService.UpdateTaskStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteTask(Guid id, CancellationToken cancellationToken)
    {
        await taskService.DeleteTaskAsync(id, cancellationToken);
        return NoContent();
    }
}
