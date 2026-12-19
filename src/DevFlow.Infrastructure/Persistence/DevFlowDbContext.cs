using DevFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DevFlow.Infrastructure.Persistence;

/// <summary>
/// Entity Framework Core database context for DevFlow.
/// </summary>
public class DevFlowDbContext(DbContextOptions<DevFlowDbContext> options) : DbContext(options)
{
    public DbSet<WorkTask> WorkTasks => Set<WorkTask>();
    public DbSet<Project> Projects => Set<Project>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DevFlowDbContext).Assembly);
    }
}
