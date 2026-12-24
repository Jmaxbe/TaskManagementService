using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="TaskTypeTransition"/>.
/// </summary>
public sealed class TaskTypeTransitionConfiguration : IEntityTypeConfiguration<TaskTypeTransition>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TaskTypeTransition> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("task_type_transitions");
        builder.HasKey(transition => new { transition.TaskTypeId, transition.FromStatusId, transition.ToStatusId });
        builder.HasOne<TaskTypeStatus>()
            .WithMany()
            .HasForeignKey(transition => new { transition.TaskTypeId, transition.FromStatusId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TaskTypeStatus>()
            .WithMany()
            .HasForeignKey(transition => new { transition.TaskTypeId, transition.ToStatusId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
