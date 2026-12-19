using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Projects;
using DevFlow.Application.Interfaces;
using DevFlow.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace DevFlow.Application.Services;

/// <summary>
/// Application service managing DevFlow projects.
/// </summary>
public class ProjectService(
    IProjectRepository projectRepository,
    ILogger<ProjectService> logger) : IProjectService
{
    public async Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken cancellationToken = default)
    {
        var projects = await projectRepository.GetAllAsync(cancellationToken);
        return projects.Select(MapToDto).ToList();
    }

    public async Task<ProjectDto> GetProjectByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await projectRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Project with ID '{id}' was not found.");

        return MapToDto(project);
    }

    public async Task<ProjectDto> CreateProjectAsync(
        CreateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = request.Name.Trim();
        if (await projectRepository.ExistsByNameAsync(normalizedName, null, cancellationToken))
        {
            throw new ConflictException($"A project named '{normalizedName}' already exists.");
        }

        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = normalizedName,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            ColorHex = request.ColorHex,
            CreatedAt = DateTime.UtcNow
        };

        await projectRepository.AddAsync(project, cancellationToken);
        logger.LogInformation("Created project {ProjectId} ({ProjectName})", project.Id, project.Name);

        return MapToDto(project);
    }

    public async Task<ProjectDto> UpdateProjectAsync(
        Guid id,
        UpdateProjectRequest request,
        CancellationToken cancellationToken = default)
    {
        var project = await projectRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Project with ID '{id}' was not found.");

        var normalizedName = request.Name.Trim();
        if (await projectRepository.ExistsByNameAsync(normalizedName, id, cancellationToken))
        {
            throw new ConflictException($"A project named '{normalizedName}' already exists.");
        }

        project.Name = normalizedName;
        project.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        project.ColorHex = request.ColorHex;

        await projectRepository.UpdateAsync(project, cancellationToken);
        logger.LogInformation("Updated project {ProjectId} ({ProjectName})", project.Id, project.Name);

        return MapToDto(project);
    }

    public async Task DeleteProjectAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var project = await projectRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Project with ID '{id}' was not found.");

        await projectRepository.DeleteAsync(project, cancellationToken);
        logger.LogInformation("Deleted project {ProjectId} ({ProjectName})", project.Id, project.Name);
    }

    private static ProjectDto MapToDto(Project project) => new(
        project.Id,
        project.Name,
        project.Description,
        project.ColorHex,
        project.CreatedAt,
        project.Tasks?.Count ?? 0);
}
