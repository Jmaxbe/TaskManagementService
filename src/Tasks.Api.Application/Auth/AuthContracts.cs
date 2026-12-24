namespace Tasks.Api.Application.Auth;

/// <summary>
/// Login request.
/// </summary>
/// <param name="Email">Account email.</param>
/// <param name="Password">Account password.</param>
public sealed record LoginRequest(string Email, string Password);

/// <summary>
/// Refresh-token request.
/// </summary>
/// <param name="RefreshToken">Raw refresh token.</param>
public sealed record RefreshRequest(string RefreshToken);

/// <summary>
/// Logout request.
/// </summary>
/// <param name="RefreshToken">Raw refresh token to revoke.</param>
public sealed record LogoutRequest(string RefreshToken);

/// <summary>
/// Password change request.
/// </summary>
/// <param name="CurrentPassword">Current password.</param>
/// <param name="NewPassword">Replacement password.</param>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

/// <summary>
/// Issued access and refresh tokens.
/// </summary>
/// <param name="AccessToken">JWT access token.</param>
/// <param name="RefreshToken">Opaque refresh token.</param>
/// <param name="ExpiresIn">Access-token lifetime in seconds.</param>
/// <param name="TokenType">Token type; always <c>Bearer</c>.</param>
public sealed record AuthTokensResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    string TokenType);

/// <summary>
/// Current-user profile returned by <c>GET /api/v1/auth/me</c>.
/// </summary>
/// <param name="Id"><see cref="Guid"/>.</param>
/// <param name="Email">Email address.</param>
/// <param name="LastName">Last name.</param>
/// <param name="FirstName">First name.</param>
/// <param name="MiddleName">Optional middle name.</param>
/// <param name="DisplayName">Formatted display name.</param>
/// <param name="AvatarUrl">Avatar URL.</param>
/// <param name="MustChangePassword">Whether a password change is required.</param>
/// <param name="CanCreateProjects">Whether the user may create projects.</param>
/// <param name="IsSystemAdmin">Whether the user is a system administrator.</param>
public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string LastName,
    string FirstName,
    string? MiddleName,
    string DisplayName,
    string AvatarUrl,
    bool MustChangePassword,
    bool CanCreateProjects,
    bool IsSystemAdmin);
