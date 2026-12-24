using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="TaskCoAuthor"/>.
/// </summary>
public sealed class TaskCoAuthorConfiguration : IEntityTypeConfiguration<TaskCoAuthor>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<TaskCoAuthor> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("task_coauthors");
        builder.HasKey(item => new { item.TaskId, item.UserId });
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.HasIndex(item => item.UserId);
        builder.HasOne(item => item.User)
            .WithMany()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
