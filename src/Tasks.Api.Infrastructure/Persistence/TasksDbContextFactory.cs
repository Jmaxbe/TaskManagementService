using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Tasks.Api.Infrastructure.Persistence;

/// <summary>
/// Design-time factory for EF Core migrations.
/// </summary>
public sealed class TasksDbContextFactory : IDesignTimeDbContextFactory<TasksDbContext>
{
    /// <inheritdoc />
    public TasksDbContext CreateDbContext(string[] args)
    {
        _ = args;
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Tasks");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = "Host=localhost;Port=5432;Database=tasks;Username=postgres;Password=postgres";
        }

        var options = new DbContextOptionsBuilder<TasksDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new TasksDbContext(options);
    }
}
