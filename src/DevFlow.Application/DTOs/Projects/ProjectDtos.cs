using System.ComponentModel.DataAnnotations;

namespace DevFlow.Application.DTOs.Projects;

public sealed record ProjectDto(
    Guid Id,
    string Name,
    string? Description,
    string ColorHex,
    DateTime CreatedAt,
    int TaskCount);

public sealed class CreateProjectRequest
{
    [Required(ErrorMessage = "Project name is required.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Project name must be between 2 and 120 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }

    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "ColorHex must be a valid 6-digit hex color (e.g., #4F46E5).")]
    public string ColorHex { get; set; } = "#4F46E5";
}

public sealed class UpdateProjectRequest
{
    [Required(ErrorMessage = "Project name is required.")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "Project name must be between 2 and 120 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }

    [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "ColorHex must be a valid 6-digit hex color (e.g., #4F46E5).")]
    public string ColorHex { get; set; } = "#4F46E5";
}
