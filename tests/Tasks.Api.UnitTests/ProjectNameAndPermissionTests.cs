using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Projects;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for project name uniqueness and project permissions.
/// </summary>
public sealed class ProjectNameAndPermissionTests
{
    /// <summary>
    /// Live project names collide case-insensitively.
    /// </summary>
    [Fact]
    public void IsTakenByLiveProject_DetectsCaseInsensitiveCollision()
    {
        var live = new[] { ProjectNameRules.Normalize("Alpha") };

        Assert.True(ProjectNameRules.IsTakenByLiveProject(live, "alpha"));
        Assert.True(ProjectNameRules.IsTakenByLiveProject(live, " ALPHA "));
        Assert.False(ProjectNameRules.IsTakenByLiveProject(live, "Beta"));
    }

    /// <summary>
    /// Project names must be 1..200 characters after trimming.
    /// </summary>
    [Fact]
    public void RequireValid_RejectsEmptyOrTooLongNames()
    {
        Assert.Throws<ArgumentException>(() => ProjectNameRules.RequireValid("  "));
        Assert.Throws<ArgumentException>(() => ProjectNameRules.RequireValid(new string('a', 201)));
        Assert.Equal("Roadmap", ProjectNameRules.RequireValid("  Roadmap  "));
    }

    /// <summary>
    /// Only SystemAdmin or CanCreateProjects may create a project.
    /// </summary>
    [Fact]
    public void CanCreateProject_RequiresAdminOrFlag()
    {
        var admin = new User { IsActive = true, IsSystemAdmin = true };
        var creator = new User { IsActive = true, CanCreateProjects = true };
        var regular = new User { IsActive = true };
        var inactiveCreator = new User { IsActive = false, CanCreateProjects = true };

        Assert.True(ProjectPermissions.CanCreateProject(admin));
        Assert.True(ProjectPermissions.CanCreateProject(creator));
        Assert.False(ProjectPermissions.CanCreateProject(regular));
        Assert.False(ProjectPermissions.CanCreateProject(inactiveCreator));
    }

    /// <summary>
    /// Owners and admins configure a project; only the owner deletes it.
    /// </summary>
    [Fact]
    public void ProjectRoles_RestrictConfigureAndDelete()
    {
        var owner = new ProjectMember { Role = ProjectRole.Owner };
        var admin = new ProjectMember { Role = ProjectRole.Admin };
        var member = new ProjectMember { Role = ProjectRole.Member };
        var viewer = new ProjectMember { Role = ProjectRole.Viewer };

        Assert.True(ProjectPermissions.CanConfigureProject(owner));
        Assert.True(ProjectPermissions.CanConfigureProject(admin));
        Assert.False(ProjectPermissions.CanConfigureProject(member));
        Assert.False(ProjectPermissions.CanConfigureProject(viewer));
        Assert.True(ProjectPermissions.CanDeleteProject(owner));
        Assert.False(ProjectPermissions.CanDeleteProject(admin));
        Assert.True(ProjectPermissions.IsAssignableMemberRole(ProjectRole.Admin));
        Assert.False(ProjectPermissions.IsAssignableMemberRole(ProjectRole.Owner));
    }

    /// <summary>
    /// Members and system administrators can view a project; others cannot.
    /// </summary>
    [Fact]
    public void CanViewProject_AllowsMemberOrSystemAdmin()
    {
        var memberUser = new User { Id = Guid.NewGuid(), IsActive = true };
        var outsider = new User { Id = Guid.NewGuid(), IsActive = true };
        var admin = new User { Id = Guid.NewGuid(), IsActive = true, IsSystemAdmin = true };
        var membership = new ProjectMember { UserId = memberUser.Id, Role = ProjectRole.Member };

        Assert.True(ProjectPermissions.CanViewProject(new ProjectAccessCheck(memberUser, membership)));
        Assert.False(ProjectPermissions.CanViewProject(new ProjectAccessCheck(outsider, Membership: null)));
        Assert.True(ProjectPermissions.CanViewProject(new ProjectAccessCheck(admin, Membership: null)));
        Assert.True(ProjectPermissions.CanListAllProjects(admin));
        Assert.False(ProjectPermissions.CanListAllProjects(memberUser));
    }
}
