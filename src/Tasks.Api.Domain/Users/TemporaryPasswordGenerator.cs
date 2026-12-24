using System.Security.Cryptography;

namespace Tasks.Api.Domain.Users;

/// <summary>
/// Generates temporary passwords for invited users.
/// </summary>
public static class TemporaryPasswordGenerator
{
    /// <summary>
    /// Temporary password length.
    /// </summary>
    public const int Length = 12;

    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Alphabet = Letters + Digits;

    /// <summary>
    /// Creates a 12-character password that contains letters and digits and satisfies <see cref="PasswordRules"/>.
    /// </summary>
    /// <param name="email">Account email; the generated password will not equal this value.</param>
    /// <returns>Temporary password.</returns>
    public static string Generate(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        for (var attempt = 0; attempt < 32; attempt++)
        {
            var chars = new char[Length];
            chars[0] = Letters[RandomNumberGenerator.GetInt32(Letters.Length)];
            chars[1] = Digits[RandomNumberGenerator.GetInt32(Digits.Length)];
            for (var i = 2; i < Length; i++)
            {
                chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            }

            Shuffle(chars);
            var password = new string(chars);
            if (PasswordRules.IsValid(password, email))
            {
                return password;
            }
        }

        throw new InvalidOperationException("Failed to generate a temporary password that satisfies the policy.");
    }

    private static void Shuffle(char[] chars)
    {
        for (var i = chars.Length - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }
    }
}
