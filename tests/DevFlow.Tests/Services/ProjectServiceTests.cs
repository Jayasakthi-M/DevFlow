using DevFlow.Application.Common;
using DevFlow.Application.DTOs.Projects;
using DevFlow.Application.Interfaces;
using DevFlow.Application.Services;
using DevFlow.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;

namespace DevFlow.Tests.Services;

public class ProjectServiceTests
{
    private readonly Mock<IProjectRepository> _projectRepoMock = new();
    private readonly Mock<ILogger<ProjectService>> _loggerMock = new();
    private readonly ProjectService _sut;

    public ProjectServiceTests()
    {
        _sut = new ProjectService(_projectRepoMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task CreateProjectAsync_ValidRequest_CreatesProject()
    {
        var request = new CreateProjectRequest
        {
            Name = "  Platform Core  ",
            Description = "  Shared services  ",
            ColorHex = "#4F46E5"
        };

        _projectRepoMock
            .Setup(r => r.ExistsByNameAsync("Platform Core", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var dto = await _sut.CreateProjectAsync(request);

        Assert.Equal("Platform Core", dto.Name);
        Assert.Equal("Shared services", dto.Description);
        Assert.Equal("#4F46E5", dto.ColorHex);
        _projectRepoMock.Verify(r => r.AddAsync(It.IsAny<Project>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateProjectAsync_DuplicateName_ThrowsConflictException()
    {
        _projectRepoMock
            .Setup(r => r.ExistsByNameAsync("Platform Core", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateProjectAsync(new CreateProjectRequest { Name = "Platform Core" }));
    }

    [Fact]
    public async Task UpdateProjectAsync_DuplicateName_ThrowsConflictException()
    {
        var id = Guid.NewGuid();
        _projectRepoMock
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Project { Id = id, Name = "Old Name" });
        _projectRepoMock
            .Setup(r => r.ExistsByNameAsync("Existing", id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.UpdateProjectAsync(id, new UpdateProjectRequest { Name = "Existing" }));
    }

    [Fact]
    public async Task GetProjectByIdAsync_Missing_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _projectRepoMock
            .Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Project?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetProjectByIdAsync(id));
    }

    [Fact]
    public async Task DeleteProjectAsync_Existing_CallsDelete()
    {
        var project = new Project { Id = Guid.NewGuid(), Name = "Archive" };
        _projectRepoMock
            .Setup(r => r.GetByIdAsync(project.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(project);

        await _sut.DeleteProjectAsync(project.Id);

        _projectRepoMock.Verify(r => r.DeleteAsync(project, It.IsAny<CancellationToken>()), Times.Once);
    }
}
