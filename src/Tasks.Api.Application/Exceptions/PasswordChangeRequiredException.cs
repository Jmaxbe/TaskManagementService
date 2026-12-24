namespace Tasks.Api.Application.Exceptions;

/// <summary>
/// Caller must change the password before using other APIs. Maps to HTTP 403 with code <c>password_change_required</c>.
/// </summary>
public sealed class PasswordChangeRequiredException : ForbiddenAppException
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PasswordChangeRequiredException"/> class.
    /// </summary>
    public PasswordChangeRequiredException()
        : base("Password change is required before using this API.", "password_change_required")
    {
    }
}
