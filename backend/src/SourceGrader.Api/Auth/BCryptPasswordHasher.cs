using Microsoft.AspNetCore.Identity;
using SourceGrader.Core.Entities;

namespace SourceGrader.Api.Auth;

/// <summary>
/// Password hasher service used to generate and verify password hashes.
/// Uses BCrypt with a work factor of 12 for security.
/// </summary>
public class BCryptPasswordHasher : IPasswordHasher<User>
{
    /// <summary>
    /// BCrypt cost factor used when hashing passwords.
    /// </summary>
    public const int WorkFactor = 12;

    /// <summary>
    /// Hashes a password using enhanced BCrypt.
    /// </summary>
    public string HashPassword(User user, string password)
        => BCrypt.Net.BCrypt.EnhancedHashPassword(password, WorkFactor);

    /// <summary>
    /// Verifies a password against a stored BCrypt hash and reports whether the hash needs to be upgraded.
    /// </summary>
    public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrEmpty(hashedPassword) || string.IsNullOrEmpty(providedPassword))
        {
            return PasswordVerificationResult.Failed;
        }

        try
        {
            if (!BCrypt.Net.BCrypt.EnhancedVerify(providedPassword, hashedPassword))
            {
                return PasswordVerificationResult.Failed;
            }

            return BCrypt.Net.BCrypt.PasswordNeedsRehash(hashedPassword, WorkFactor)
                ? PasswordVerificationResult.SuccessRehashNeeded
                : PasswordVerificationResult.Success;
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // Stored value is not a BCrypt hash.
            return PasswordVerificationResult.Failed;
        }
    }
}
