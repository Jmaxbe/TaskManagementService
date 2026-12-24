using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.Infrastructure.Persistence.Configurations;

/// <summary>
/// EF Core mapping for <see cref="Project"/>.
/// </summary>
public sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ToTable("projects");
        builder.HasKey(project => project.Id);
        builder.Property(project => project.Name).HasMaxLength(200).IsRequired();
        builder.Property(project => project.NameNormalized).HasMaxLength(200).IsRequired();
        builder.Property(project => project.CreatedAt).IsRequired();
        builder.Property(project => project.UpdatedAt).IsRequired();
        builder.HasIndex(project => project.NameNormalized)
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");
        builder.Ignore(project => project.IsDeleted);
        builder.HasMany(project => project.Members)
            .WithOne(member => member.Project)
            .HasForeignKey(member => member.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(project => project.TaskTypes)
            .WithOne(type => type.Project)
            .HasForeignKey(type => type.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
