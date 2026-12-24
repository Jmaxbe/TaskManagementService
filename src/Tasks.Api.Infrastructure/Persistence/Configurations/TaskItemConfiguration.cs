using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="TaskItem"/>.
/// </summary>
public sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("tasks");
        builder.HasKey(task => task.Id);
        builder.Property(task => task.Title).HasMaxLength(200).IsRequired();
        builder.Property(task => task.Description).HasMaxLength(4000);
        builder.Property(task => task.CreatedAt).IsRequired();
        builder.Property(task => task.UpdatedAt).IsRequired();
        builder.Ignore(task => task.IsDeleted);
        builder.HasIndex(task => task.ProjectId);
        builder.HasIndex(task => task.TypeId);
        builder.HasIndex(task => task.StatusId);
        builder.HasIndex(task => task.AssigneeId);
        builder.HasIndex(task => task.ReporterId);
        builder.HasIndex(task => new { task.ProjectId, task.DeletedAt });
        builder.HasOne(task => task.Project)
            .WithMany()
            .HasForeignKey(task => task.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(task => task.Type)
            .WithMany()
            .HasForeignKey(task => task.TypeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TaskTypeStatus>()
            .WithMany()
            .HasForeignKey(task => new { task.TypeId, task.StatusId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(task => task.Reporter)
            .WithMany()
            .HasForeignKey(task => task.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(task => task.Assignee)
            .WithMany()
            .HasForeignKey(task => task.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(task => task.CoAuthors)
            .WithOne(item => item.Task)
            .HasForeignKey(item => item.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(task => task.Watchers)
            .WithOne(item => item.Task)
            .HasForeignKey(item => item.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(task => task.Comments)
            .WithOne(comment => comment.Task)
            .HasForeignKey(comment => comment.TaskId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
