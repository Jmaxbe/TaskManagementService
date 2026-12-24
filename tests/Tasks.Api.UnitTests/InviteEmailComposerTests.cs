using Tasks.Api.Application.Users;
using Tasks.Api.Domain.Entities;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for invitation email content.
/// </summary>
public sealed class InviteEmailComposerTests
{
    /// <summary>
    /// Invitation mail includes the login URL, email, temporary password, and password-change requirement.
    /// </summary>
    [Fact]
    public void Compose_IncludesLoginEmailPasswordAndChangeRequirement()
    {
        var composer = new InviteEmailComposer(new InviteEmailOptions { LoginUrl = "https://tasks.example/login" });
        var user = new User
        {
            Email = "ivanov@example.com",
            LastName = "Ivanov",
            FirstName = "Ivan",
            MiddleName = "Ivanovich",
        };

        var message = composer.Compose(new InviteEmailRequest(user, "TempPass12ab"));

        Assert.Equal("ivanov@example.com", message.To);
        Assert.Equal("Your Task Management Service account", message.Subject);
        Assert.Contains("Login URL: https://tasks.example/login", message.Body, StringComparison.Ordinal);
        Assert.Contains("Email: ivanov@example.com", message.Body, StringComparison.Ordinal);
        Assert.Contains("Temporary password: TempPass12ab", message.Body, StringComparison.Ordinal);
        Assert.Contains("You must change this password on first login.", message.Body, StringComparison.Ordinal);
    }
}
