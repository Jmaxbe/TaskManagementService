using Microsoft.EntityFrameworkCore;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Infrastructure.Persistence.Outbox;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Tasks API database.
/// </summary>
public sealed class TasksDbContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TasksDbContext"/> class.
    /// </summary>
    /// <param name="options"><see cref="DbContextOptions{TasksDbContext}"/>.</param>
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

    /// <summary>
    /// Gets the tasks set.
    /// </summary>
    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    /// <summary>
    /// Gets the task coauthors set.
    /// </summary>
    public DbSet<TaskCoAuthor> TaskCoAuthors => Set<TaskCoAuthor>();

    /// <summary>
    /// Gets the task watchers set.
    /// </summary>
    public DbSet<TaskWatcher> TaskWatchers => Set<TaskWatcher>();

    /// <summary>
    /// Gets the comments set.
    /// </summary>
    public DbSet<Comment> Comments => Set<Comment>();

    /// <summary>
    /// Gets the idempotency keys set.
    /// </summary>
    public DbSet<IdempotencyKey> IdempotencyKeys => Set<IdempotencyKey>();

    /// <summary>
    /// Gets the HTTP listener outbox set.
    /// </summary>
    public DbSet<SyncOutboxMessage> SyncOutbox => Set<SyncOutboxMessage>();

    /// <summary>
    /// Gets the RabbitMQ outbox set.
    /// </summary>
    public DbSet<RabbitOutboxMessage> RabbitOutbox => Set<RabbitOutboxMessage>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TasksDbContext).Assembly);
    }
}
