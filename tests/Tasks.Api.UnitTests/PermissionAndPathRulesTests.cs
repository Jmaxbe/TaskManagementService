using Tasks.Api.Application.Security;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for admin permission checks and password-change path rules.
/// </summary>
public sealed class PermissionAndPathRulesTests
{
    /// <summary>
    /// Only an active system administrator may administer users.
    /// </summary>
    [Fact]
    public void CanAdministerUsers_RequiresActiveSystemAdmin()
    {
        var admin = new User { IsActive = true, IsSystemAdmin = true };
        var inactiveAdmin = new User { IsActive = false, IsSystemAdmin = true };
        var regular = new User { IsActive = true, IsSystemAdmin = false };

        Assert.True(UserPermissions.CanAdministerUsers(admin));
        Assert.False(UserPermissions.CanAdministerUsers(inactiveAdmin));
        Assert.False(UserPermissions.CanAdministerUsers(regular));
    }

    /// <summary>
    /// Avatar changes are allowed for the owner or a system administrator.
    /// </summary>
    [Fact]
    public void CanChangeAvatar_AllowsOwnerOrAdmin()
    {
        var ownerId = Guid.NewGuid();
        var owner = new User { Id = ownerId, IsActive = true };
        var other = new User { Id = Guid.NewGuid(), IsActive = true };
        var admin = new User { Id = Guid.NewGuid(), IsActive = true, IsSystemAdmin = true };

        Assert.True(UserPermissions.CanChangeAvatar(owner, ownerId));
        Assert.False(UserPermissions.CanChangeAvatar(other, ownerId));
        Assert.True(UserPermissions.CanChangeAvatar(admin, ownerId));
    }

    /// <summary>
    /// While a password change is required, only me and change-password are allowed.
    /// </summary>
    [Fact]
    public void AuthPathRules_AllowsOnlyMeAndChangePassword()
    {
        Assert.True(AuthPathRules.IsAllowedDuringPasswordChange(new HttpRequestPath("GET", "/api/v1/auth/me")));
        Assert.True(AuthPathRules.IsAllowedDuringPasswordChange(new HttpRequestPath("POST", "/api/v1/auth/change-password")));
        Assert.False(AuthPathRules.IsAllowedDuringPasswordChange(new HttpRequestPath("GET", "/api/v1/admin/users")));
        Assert.False(AuthPathRules.IsAllowedDuringPasswordChange(new HttpRequestPath("GET", "/api/v1/users/suggest")));
    }
}
