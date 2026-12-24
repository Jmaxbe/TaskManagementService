namespace Tasks.Api.Application.Users;

/// <summary>
/// Request to create a user as system administrator.
/// </summary>
/// <param name="Email">Unique email.</param>
/// <param name="LastName">Last name.</param>
/// <param name="FirstName">First name.</param>
/// <param name="MiddleName">Optional middle name.</param>
/// <param name="CanCreateProjects">Whether the user may create projects.</param>
public sealed record CreateUserRequest(
    string Email,
    string LastName,
    string FirstName,
    string? MiddleName,
    bool CanCreateProjects);

/// <summary>
/// Partial update of a user by system administrator.
/// </summary>
/// <param name="CanCreateProjects">Optional project-creation flag.</param>
/// <param name="Email">Optional replacement email.</param>
/// <param name="IsActive">Optional active flag; <see langword="false"/> deactivates the user.</param>
public sealed record UpdateUserRequest(
    bool? CanCreateProjects,
    string? Email,
    bool? IsActive);

/// <summary>
/// Admin view of a user.
/// </summary>
/// <param name="Id"><see cref="Guid"/>.</param>
/// <param name="Email">Email address.</param>
/// <param name="LastName">Last name.</param>
/// <param name="FirstName">First name.</param>
/// <param name="MiddleName">Optional middle name.</param>
/// <param name="DisplayName">Formatted display name.</param>
/// <param name="MustChangePassword">Whether a password change is required.</param>
/// <param name="CanCreateProjects">Whether the user may create projects.</param>
/// <param name="IsSystemAdmin">Whether the user is a system administrator.</param>
/// <param name="IsActive">Whether the account is active.</param>
/// <param name="CreatedAt"><see cref="DateTimeOffset"/>.</param>
/// <param name="UpdatedAt"><see cref="DateTimeOffset"/>.</param>
public sealed record AdminUserResponse(
    Guid Id,
    string Email,
    string LastName,
    string FirstName,
    string? MiddleName,
    string DisplayName,
    bool MustChangePassword,
    bool CanCreateProjects,
    bool IsSystemAdmin,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// User lookup by email.
/// </summary>
/// <param name="Id"><see cref="Guid"/>.</param>
/// <param name="Email">Email address.</param>
/// <param name="DisplayName">Formatted display name.</param>
/// <param name="AvatarUrl">Avatar URL.</param>
public sealed record UserLookupResponse(
    Guid Id,
    string Email,
    string DisplayName,
    string AvatarUrl);

/// <summary>
/// Autocomplete item.
/// </summary>
/// <param name="Id"><see cref="Guid"/>.</param>
/// <param name="Email">Email address.</param>
/// <param name="DisplayName">Formatted display name.</param>
/// <param name="AvatarUrl">Avatar URL.</param>
public sealed record UserSuggestItemResponse(
    Guid Id,
    string Email,
    string DisplayName,
    string AvatarUrl);
