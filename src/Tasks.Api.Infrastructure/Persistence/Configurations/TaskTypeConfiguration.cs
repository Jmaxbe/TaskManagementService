using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="TaskType"/>.
/// </summary>
public sealed class TaskTypeConfiguration : IEntityTypeConfiguration<TaskType>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TaskType> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("task_types");
        builder.HasKey(type => type.Id);
        builder.Property(type => type.Name).HasMaxLength(200).IsRequired();
        builder.Property(type => type.NameNormalized).HasMaxLength(200).IsRequired();
        builder.Property(type => type.Description).HasMaxLength(4000);
        builder.Property(type => type.CreatedAt).IsRequired();
        builder.Property(type => type.UpdatedAt).IsRequired();
        builder.HasIndex(type => new { type.ProjectId, type.NameNormalized }).IsUnique();
        builder.HasMany(type => type.Statuses)
            .WithOne(status => status.TaskType)
            .HasForeignKey(status => status.TaskTypeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(type => type.Transitions)
            .WithOne(transition => transition.TaskType)
            .HasForeignKey(transition => transition.TaskTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
