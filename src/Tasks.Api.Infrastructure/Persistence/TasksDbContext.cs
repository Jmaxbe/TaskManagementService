using Microsoft.EntityFrameworkCore;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Tasks API database.
/// </summary>
public sealed class TasksDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TasksDbContext"/> class.
    /// </summary>
    /// <param name="options">Context options.</param>
    public TasksDbContext(DbContextOptions<TasksDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Gets the users set.
    /// </summary>
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Gets the refresh tokens set.
    /// </summary>
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    /// <summary>
    /// Gets the projects set.
    /// </summary>
    public DbSet<Project> Projects => Set<Project>();

    /// <summary>
    /// Gets the project members set.
    /// </summary>
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();

    /// <summary>
    /// Gets the task types set.
    /// </summary>
    public DbSet<TaskType> TaskTypes => Set<TaskType>();

    /// <summary>
    /// Gets the task type statuses set.
    /// </summary>
    public DbSet<TaskTypeStatus> TaskTypeStatuses => Set<TaskTypeStatus>();

    /// <summary>
    /// Gets the task type transitions set.
    /// </summary>
    public DbSet<TaskTypeTransition> TaskTypeTransitions => Set<TaskTypeTransition>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TasksDbContext).Assembly);
    }
}
