using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="TaskTypeStatus"/>.
/// </summary>
public sealed class TaskTypeStatusConfiguration : IEntityTypeConfiguration<TaskTypeStatus>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TaskTypeStatus> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("task_type_statuses");
        builder.HasKey(status => new { status.TaskTypeId, status.StatusId });
        builder.Property(status => status.Name).HasMaxLength(100).IsRequired();
        builder.Property(status => status.NameNormalized).HasMaxLength(100).IsRequired();
        builder.Property(status => status.Order).IsRequired();
        builder.HasIndex(status => new { status.TaskTypeId, status.NameNormalized })
            .IsUnique()
            .HasDatabaseName("IX_task_type_statuses_TaskTypeId_NameNormalized");
        builder.HasIndex(status => status.TaskTypeId)
            .IsUnique()
            .HasFilter("\"IsInitial\" = TRUE")
            .HasDatabaseName("IX_task_type_statuses_TaskTypeId_Initial");
    }
}
