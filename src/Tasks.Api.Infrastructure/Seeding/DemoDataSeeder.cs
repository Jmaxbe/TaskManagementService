using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;
using Tasks.Api.Infrastructure.Persistence;

namespace Tasks.Api.Infrastructure.Seeding;

/// <summary>
/// Inserts a small realistic dataset for local demonstration.
/// </summary>
public sealed class DemoDataSeeder
{
    private const string ProjectName = "Warehouse rollout";

    private readonly TasksDbContext _dbContext;
    private readonly DemoSeedOptions _options;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;
    private readonly ITaskDomainEventSink _events;
    private readonly ILogger<DemoDataSeeder> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="DemoDataSeeder"/> class.
    /// </summary>
    /// <param name="dbContext"><see cref="TasksDbContext"/>.</param>
    /// <param name="options"><see cref="DemoSeedOptions"/>.</param>
    /// <param name="passwordHasher"><see cref="IPasswordHasher"/>.</param>
    /// <param name="clock"><see cref="IClock"/>.</param>
    /// <param name="events"><see cref="ITaskDomainEventSink"/>.</param>
    /// <param name="logger"><see cref="ILogger{DemoDataSeeder}"/>.</param>
    public DemoDataSeeder(
        TasksDbContext dbContext,
        IOptions<DemoSeedOptions> options,
        IPasswordHasher passwordHasher,
        IClock clock,
        ITaskDomainEventSink events,
        ILogger<DemoDataSeeder> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _dbContext = dbContext;
        _options = options.Value;
        _passwordHasher = passwordHasher;
        _clock = clock;
        _events = events;
        _logger = logger;
    }

    /// <summary>
    /// Seeds demo users, a project, tasks, and comments when enabled and missing.
    /// </summary>
    /// <param name="cancellationToken"><see cref="CancellationToken"/>.</param>
    /// <returns>A task that completes when seeding finishes.</returns>
    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return;
        }

        if (await _dbContext.Projects.AnyAsync(
                project => project.NameNormalized == ProjectNameRules.Normalize(ProjectName),
                cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var now = _clock.UtcNow;
        var ivan = CreateUser("ivan.petrov@example.local", "Petrov", "Ivan", "Sergeevich", canCreateProjects: true, now);
        var maria = CreateUser("maria.sidorova@example.local", "Sidorova", "Maria", "Ivanovna", canCreateProjects: false, now);
        var alexey = CreateUser("alexey.smirnov@example.local", "Smirnov", "Alexey", "Petrovich", canCreateProjects: false, now);
        var olga = CreateUser("olga.kuznetsova@example.local", "Kuznetsova", "Olga", "Nikolaevna", canCreateProjects: false, now);
        _dbContext.Users.AddRange(ivan, maria, alexey, olga);

        var project = new Project
        {
            Id = Guid.NewGuid(),
            Name = ProjectName,
            NameNormalized = ProjectNameRules.Normalize(ProjectName),
            CreatedAt = now,
            UpdatedAt = now,
        };
        _dbContext.Projects.Add(project);
        _dbContext.ProjectMembers.AddRange(
            Member(project.Id, ivan.Id, ProjectRole.Owner, now),
            Member(project.Id, maria.Id, ProjectRole.Admin, now),
            Member(project.Id, alexey.Id, ProjectRole.Member, now),
            Member(project.Id, olga.Id, ProjectRole.Viewer, now));

        var taskType = CreateType(project.Id, TaskTypeNameRules.DefaultTypeName, now);
        var bugType = CreateType(project.Id, "Bug", now);
        _dbContext.TaskTypes.AddRange(taskType, bugType);

        var intake = CreateTask(project.Id, taskType, ivan.Id, "Collect scanner requirements", "Interview warehouse leads.", alexey.Id, now);
        var scanners = CreateTask(project.Id, taskType, ivan.Id, "Order handheld scanners", "Need 24 devices before Friday.", maria.Id, now.AddMinutes(5));
        var defect = CreateTask(project.Id, bugType, maria.Id, "Dock 3 scanner drops Wi-Fi", "Reproduced on firmware 2.4.", alexey.Id, now.AddMinutes(10));
        defect.Watchers.Add(new TaskWatcher { TaskId = defect.Id, UserId = olga.Id, CreatedAt = now });
        scanners.StatusId = StatusId(taskType, DefaultWorkflow.InProgressStatusName);
        _dbContext.Tasks.AddRange(intake, scanners, defect);

        var comment = new Comment
        {
            Id = Guid.NewGuid(),
            TaskId = scanners.Id,
            AuthorId = maria.Id,
            Body = "Vendor confirmed delivery for Thursday morning.",
            CreatedAt = now.AddMinutes(12),
            UpdatedAt = now.AddMinutes(12),
        };
        _dbContext.Comments.Add(comment);

        await RecordCreatedAsync(ivan.Id, project.Id, intake, now, cancellationToken).ConfigureAwait(false);
        await RecordCreatedAsync(ivan.Id, project.Id, scanners, now.AddMinutes(5), cancellationToken).ConfigureAwait(false);
        await RecordCreatedAsync(maria.Id, project.Id, defect, now.AddMinutes(10), cancellationToken).ConfigureAwait(false);
        await _events.RecordAsync(
            new TaskDomainEvent(
                Guid.NewGuid(),
                now.AddMinutes(12),
                maria.Id,
                project.Id,
                scanners.Id,
                "CommentAdded",
                new { commentId = comment.Id, body = comment.Body }),
            cancellationToken).ConfigureAwait(false);

        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Seeded demo project {ProjectName}", ProjectName);
    }

    private User CreateUser(
        string email,
        string lastName,
        string firstName,
        string middleName,
        bool canCreateProjects,
        DateTimeOffset now)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = email,
            LastName = lastName,
            FirstName = firstName,
            MiddleName = middleName,
            MustChangePassword = false,
            CanCreateProjects = canCreateProjects,
            IsSystemAdmin = false,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        user.PasswordHash = _passwordHasher.Hash(new PasswordHashRequest(user, _options.Password));
        return user;
    }

    private static ProjectMember Member(Guid projectId, Guid userId, ProjectRole role, DateTimeOffset now)
    {
        return new ProjectMember
        {
            ProjectId = projectId,
            UserId = userId,
            Role = role,
            CreatedAt = now,
        };
    }

    private static TaskType CreateType(Guid projectId, string name, DateTimeOffset now)
    {
        var taskType = new TaskType
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            Name = name,
            NameNormalized = TaskTypeNameRules.Normalize(name),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var workflow = DefaultWorkflow.CopyTo(taskType.Id);
        foreach (var status in workflow.Statuses)
        {
            taskType.Statuses.Add(status);
        }

        foreach (var transition in workflow.Transitions)
        {
            taskType.Transitions.Add(transition);
        }

        return taskType;
    }

    private static TaskItem CreateTask(
        Guid projectId,
        TaskType type,
        Guid reporterId,
        string title,
        string description,
        Guid assigneeId,
        DateTimeOffset now)
    {
        return new TaskItem
        {
            Id = Guid.NewGuid(),
            ProjectId = projectId,
            TypeId = type.Id,
            StatusId = StatusId(type, DefaultWorkflow.NewStatusName),
            Title = title,
            Description = description,
            ReporterId = reporterId,
            AssigneeId = assigneeId,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    private static Guid StatusId(TaskType type, string name)
    {
        return type.Statuses.Single(status => status.Name == name).StatusId;
    }

    private Task RecordCreatedAsync(
        Guid actorId,
        Guid projectId,
        TaskItem task,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken)
    {
        return _events.RecordAsync(
            new TaskDomainEvent(
                Guid.NewGuid(),
                occurredAt,
                actorId,
                projectId,
                task.Id,
                "TaskCreated",
                new { title = task.Title, typeId = task.TypeId, assigneeId = task.AssigneeId }),
            cancellationToken);
    }
}
