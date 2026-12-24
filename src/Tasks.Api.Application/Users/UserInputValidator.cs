using System.Net.Mail;
using Tasks.Api.Application.Exceptions;

namespace Tasks.Api.Application.Users;

/// <summary>
/// Validates user and email input.
/// </summary>
public static class UserInputValidator
{
    /// <summary>
    /// Maximum email length.
    /// </summary>
    public const int MaxEmailLength = 256;

    /// <summary>
    /// Maximum name-part length.
    /// </summary>
    public const int MaxNameLength = 100;

    /// <summary>
    /// Normalizes and validates an email address.
    /// </summary>
    /// <param name="email">Raw email.</param>
    /// <returns>Trimmed email.</returns>
    public static string RequireEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ValidationAppException("email", "Email is required.");
        }

        var trimmed = email.Trim();
        if (trimmed.Length > MaxEmailLength)
        {
            throw new ValidationAppException("email", $"Email must be at most {MaxEmailLength} characters.");
        }

        try
        {
            var parsed = new MailAddress(trimmed);
            if (!string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                throw new ValidationAppException("email", "Email is invalid.");
            }
        }
        catch (FormatException)
        {
            throw new ValidationAppException("email", "Email is invalid.");
        }

        return trimmed.ToLowerInvariant();
    }

    /// <summary>
    /// Validates a required name part.
    /// </summary>
    /// <param name="request"><see cref="NameFieldRequest"/>.</param>
    /// <returns>Trimmed name.</returns>
    public static string RequireName(NameFieldRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Value))
        {
            throw new ValidationAppException(request.Field, $"{request.DisplayName} is required.");
        }

        var trimmed = request.Value.Trim();
        if (trimmed.Length > MaxNameLength)
        {
            throw new ValidationAppException(request.Field, $"{request.DisplayName} must be at most {MaxNameLength} characters.");
        }

        return trimmed;
    }

    /// <summary>
    /// Validates an optional middle name.
    /// </summary>
    /// <param name="middleName">Optional middle name.</param>
    /// <returns>Trimmed middle name, or <see langword="null"/>.</returns>
    public static string? OptionalMiddleName(string? middleName)
    {
        if (string.IsNullOrWhiteSpace(middleName))
        {
            return null;
        }

        var trimmed = middleName.Trim();
        if (trimmed.Length > MaxNameLength)
        {
            throw new ValidationAppException("middleName", $"Middle name must be at most {MaxNameLength} characters.");
        }

        return trimmed;
    }
}

/// <summary>
/// Required name field validation input.
/// </summary>
/// <param name="Field">JSON field name.</param>
/// <param name="DisplayName">Human-readable field name.</param>
/// <param name="Value">Raw value.</param>
public sealed record NameFieldRequest(string Field, string DisplayName, string? Value);
