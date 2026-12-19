using DevFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DevFlow.Infrastructure.Persistence.Configurations;

/// <summary>
/// Configures the database schema and constraints for <see cref="Project"/>.
/// </summary>
public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(p => p.Description)
            .HasMaxLength(500);

        builder.Property(p => p.ColorHex)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("#4F46E5");

        builder.Property(p => p.CreatedAt)
            .IsRequired();

        builder.HasIndex(p => p.Name)
            .IsUnique();
    }
}
