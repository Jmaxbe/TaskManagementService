namespace Tasks.Api.Domain.Users;

/// <summary>
/// Password policy: minimum 8 characters, at least one letter and one digit, and not equal to the email.
/// </summary>
public static class PasswordRules
{
    /// <summary>
    /// Minimum password length.
    /// </summary>
    public const int MinimumLength = 8;

    /// <summary>
    /// Validates a candidate password against the policy.
    /// </summary>
    /// <param name="password">Candidate password.</param>
    /// <param name="email">Account email used for the equality check.</param>
    /// <returns>Validation errors; empty when the password is acceptable.</returns>
    public static IReadOnlyList<string> Validate(string? password, string? email)
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(password))
        {
            errors.Add("Password is required.");
            return errors;
        }

        if (password.Length < MinimumLength)
        {
            errors.Add($"Password must be at least {MinimumLength} characters.");
        }

        if (!password.Any(char.IsLetter))
        {
            errors.Add("Password must contain at least one letter.");
        }

        if (!password.Any(char.IsDigit))
        {
            errors.Add("Password must contain at least one digit.");
        }

        if (!string.IsNullOrEmpty(email)
            && string.Equals(password, email, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("Password must not equal the email.");
        }

        return errors;
    }

    /// <summary>
    /// Determines whether the password satisfies the policy.
    /// </summary>
    /// <param name="password">Candidate password.</param>
    /// <param name="email">Account email used for the equality check.</param>
    /// <returns><see langword="true"/> when the password is acceptable.</returns>
    public static bool IsValid(string? password, string? email) => Validate(password, email).Count == 0;
}
