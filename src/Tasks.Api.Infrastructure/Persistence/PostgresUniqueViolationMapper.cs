using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tasks.Api.Application.Exceptions;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// Maps PostgreSQL unique violations to application conflict errors.
/// </summary>
public static class PostgresUniqueViolationMapper
{
    /// <summary>
    /// PostgreSQL unique_violation SQLSTATE.
    /// </summary>
    public const string UniqueViolationSqlState = "23505";

    /// <summary>
    /// Unique live project name index.
    /// </summary>
    public const string LiveProjectNameIndex = "IX_projects_NameNormalized";

    /// <summary>
    /// Unique owner-per-project index.
    /// </summary>
    public const string ProjectOwnerIndex = "IX_project_members_ProjectId_Owner";

    /// <summary>
    /// Unique case-insensitive status name index.
    /// </summary>
    public const string StatusNameIndex = "IX_task_type_statuses_TaskTypeId_NameNormalized";

    /// <summary>
    /// Unique initial status index.
    /// </summary>
    public const string InitialStatusIndex = "IX_task_type_statuses_TaskTypeId_Initial";

    /// <summary>
    /// Unique type name index.
    /// </summary>
    public const string TaskTypeNameIndex = "IX_task_types_ProjectId_NameNormalized";

    /// <summary>
    /// Unique idempotency key per user.
    /// </summary>
    public const string IdempotencyUserKeyIndex = "IX_idempotency_keys_UserId_Key";

    /// <summary>
    /// Attempts to map a database update failure to a conflict exception.
    /// </summary>
    /// <param name="exception"><see cref="DbUpdateException"/>.</param>
    /// <returns>A conflict exception when the failure is a unique violation; otherwise <see langword="null"/>.</returns>
    public static ConflictAppException? TryMap(DbUpdateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        if (exception.InnerException is not PostgresException postgres
            || postgres.SqlState != UniqueViolationSqlState)
        {
            return null;
        }

        return new ConflictAppException(MessageFor(postgres.ConstraintName));
    }

    private static string MessageFor(string? constraintName)
    {
        return constraintName switch
        {
            LiveProjectNameIndex => "A live project with this name already exists.",
            ProjectOwnerIndex => "A project can have only one owner.",
            StatusNameIndex => "A status with this name already exists on the type.",
            InitialStatusIndex => "A type can have only one initial status.",
            TaskTypeNameIndex => "A type with this name already exists in the project.",
            IdempotencyUserKeyIndex => "The Idempotency-Key is already in use.",
            _ => "The request conflicts with existing data.",
        };
    }
}
