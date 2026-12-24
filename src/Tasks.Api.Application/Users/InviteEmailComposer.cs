using Tasks.Api.Application.Abstractions;
using Tasks.Api.Domain.Entities;
using Tasks.Api.Domain.Users;

namespace Tasks.Api.Application.Users;

/// <summary>
/// Builds the English invitation email.
/// </summary>
public sealed class InviteEmailComposer
{
    private readonly InviteEmailOptions _options;

    /// <summary>
    /// Initializes a new instance of the <see cref="InviteEmailComposer"/> class.
    /// </summary>
    /// <param name="options"><see cref="InviteEmailOptions"/>.</param>
    public InviteEmailComposer(InviteEmailOptions options)
    {
        _options = options;
    }

    /// <summary>
    /// Composes the invitation message. The temporary password is included only in the email body.
    /// </summary>
    /// <param name="request"><see cref="InviteEmailRequest"/>.</param>
    /// <returns>Email message.</returns>
    public EmailMessage Compose(InviteEmailRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var displayName = UserDisplayName.Format(request.User);
        var body =
            $"""
            Hello {displayName},

            An account has been created for you in Task Management Service.

            Login URL: {_options.LoginUrl}
            Email: {request.User.Email}
            Temporary password: {request.TemporaryPassword}

            You must change this password on first login.

            """;

        return new EmailMessage(request.User.Email, "Your Task Management Service account", body);
    }
}

/// <summary>
/// Invitation email input. The temporary password must not be logged.
/// </summary>
/// <param name="User"><see cref="User"/>.</param>
/// <param name="TemporaryPassword">Temporary password.</param>
public sealed record InviteEmailRequest(User User, string TemporaryPassword);

/// <summary>
/// Invitation email configuration.
/// </summary>
public sealed class InviteEmailOptions
{
    /// <summary>
    /// Configuration section name.
    /// </summary>
    public const string SectionName = "Mail";

    /// <summary>
    /// Gets or sets the login URL included in invitation emails.
    /// </summary>
    public string LoginUrl { get; set; } = "http://localhost:5080/swagger";
}
