using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tasks.Api.Infrastructure.Persistence;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for mapping PostgreSQL unique violations to conflict errors.
/// </summary>
public sealed class PostgresUniqueViolationMapperTests
{
    /// <summary>
    /// SQLSTATE 23505 is mapped to a conflict instead of an unhandled failure.
    /// </summary>
    [Fact]
    public void TryMap_UniqueViolation_ReturnsConflict()
    {
        var postgres = new PostgresException("duplicate key", "ERROR", "ERROR", "23505");
        var exception = new DbUpdateException("update failed", postgres);

        var conflict = PostgresUniqueViolationMapper.TryMap(exception);

        Assert.NotNull(conflict);
        Assert.Equal(409, conflict.StatusCode);
    }

    /// <summary>
    /// Non-unique failures are not mapped.
    /// </summary>
    [Fact]
    public void TryMap_OtherFailure_ReturnsNull()
    {
        var exception = new DbUpdateException("update failed", new InvalidOperationException("boom"));
        Assert.Null(PostgresUniqueViolationMapper.TryMap(exception));
    }
}
