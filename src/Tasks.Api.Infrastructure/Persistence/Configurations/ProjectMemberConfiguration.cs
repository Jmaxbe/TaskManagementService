using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="ProjectMember"/>.
/// </summary>
public sealed class ProjectMemberConfiguration : IEntityTypeConfiguration<ProjectMember>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ProjectMember> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("project_members");
        builder.HasKey(member => new { member.ProjectId, member.UserId });
        builder.Property(member => member.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(member => member.CreatedAt).IsRequired();
        builder.HasIndex(member => member.UserId);
        builder.HasIndex(member => member.ProjectId)
            .IsUnique()
            .HasFilter("\"Role\" = 'Owner'")
            .HasDatabaseName("IX_project_members_ProjectId_Owner");
        builder.HasOne(member => member.User)
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
