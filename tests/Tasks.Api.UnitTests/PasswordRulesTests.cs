using Tasks.Api.Domain.Users;

namespace Tasks.Api.UnitTests;

/// <summary>
/// Unit tests for the password policy.
/// </summary>
public sealed class PasswordRulesTests
{
    /// <summary>
    /// Accepts a password that meets every rule.
    /// </summary>
    [Fact]
    public void Validate_AcceptsCompliantPassword()
    {
        var errors = PasswordRules.Validate("Secret12", "user@example.com");
        Assert.Empty(errors);
        Assert.True(PasswordRules.IsValid("Secret12", "user@example.com"));
    }

    /// <summary>
    /// Rejects passwords shorter than eight characters.
    /// </summary>
    [Fact]
    public void Validate_RejectsShortPassword()
    {
        var errors = PasswordRules.Validate("Ab1", "user@example.com");
        Assert.Contains(errors, error => error.Contains("at least 8", StringComparison.Ordinal));
    }

    /// <summary>
    /// Rejects passwords without a letter or a digit.
    /// </summary>
    /// <param name="password">Candidate password.</param>
    [Theory]
    [InlineData("12345678")]
    [InlineData("abcdefgh")]
    public void Validate_RejectsMissingLetterOrDigit(string password)
    {
        Assert.False(PasswordRules.IsValid(password, "user@example.com"));
    }

    /// <summary>
    /// Rejects a password that equals the email, ignoring case.
    /// </summary>
    [Fact]
    public void Validate_RejectsPasswordEqualToEmail()
    {
        var errors = PasswordRules.Validate("User@Example.com", "user@example.com");
        Assert.Contains(errors, error => error.Contains("email", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Generated temporary passwords satisfy the policy and length.
    /// </summary>
    [Fact]
    public void TemporaryPasswordGenerator_ProducesCompliantPassword()
    {
        var password = TemporaryPasswordGenerator.Generate("invitee@example.com");
        Assert.Equal(TemporaryPasswordGenerator.Length, password.Length);
        Assert.True(PasswordRules.IsValid(password, "invitee@example.com"));
        Assert.Contains(password, char.IsLetter);
        Assert.Contains(password, char.IsDigit);
    }
}
