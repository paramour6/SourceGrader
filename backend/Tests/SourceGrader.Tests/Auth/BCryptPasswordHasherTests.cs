using Microsoft.AspNetCore.Identity;
using SourceGrader.Api.Auth;
using SourceGrader.Core.Entities;

namespace SourceGrader.Tests.Auth;

/// <summary>
/// Unit tests for BCryptPasswordHasher.
/// </summary>
public class BCryptPasswordHasherTests
{
    private readonly BCryptPasswordHasher _hasher = new();
    private readonly User _user = new();

    [Fact]
    public void HashPassword_ProducesSaltedBCryptHash()
    {
        var first = _hasher.HashPassword(_user, "Passw0rd!");
        var second = _hasher.HashPassword(_user, "Passw0rd!");

        Assert.StartsWith("$2", first);
        Assert.NotEqual("Passw0rd!", first);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Verify_CorrectPassword_Succeeds()
    {
        var hash = _hasher.HashPassword(_user, "Passw0rd!");

        Assert.Equal(PasswordVerificationResult.Success, _hasher.VerifyHashedPassword(_user, hash, "Passw0rd!"));
    }

    [Fact]
    public void Verify_WrongPassword_Fails()
    {
        var hash = _hasher.HashPassword(_user, "Passw0rd!");

        Assert.Equal(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(_user, hash, "passw0rd!"));
    }

    [Fact]
    public void Verify_LongPasswordsDifferingAfter72Bytes_Fail()
    {
        var prefix = new string('a', 100);
        var hash = _hasher.HashPassword(_user, prefix + "1");

        Assert.Equal(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(_user, hash, prefix + "2"));
    }

    [Fact]
    public void Verify_LowerWorkFactorHash_RequestsRehash()
    {
        var weak = BCrypt.Net.BCrypt.EnhancedHashPassword("Passw0rd!", 4);

        Assert.Equal(PasswordVerificationResult.SuccessRehashNeeded, _hasher.VerifyHashedPassword(_user, weak, "Passw0rd!"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-bcrypt-hash")]
    public void Verify_InvalidStoredHash_Fails(string stored)
    {
        Assert.Equal(PasswordVerificationResult.Failed, _hasher.VerifyHashedPassword(_user, stored, "Passw0rd!"));
    }
}
