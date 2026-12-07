using System.ComponentModel.DataAnnotations;
using FMS.BusinessLogic.DTOs.Auth;
using FMS.BusinessLogic.DTOs.Users;
using Xunit;

namespace FMS.Tests;

public sealed class PasswordPolicyTests
{
    private static bool IsValid(object dto) =>
        Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), validateAllProperties: true);

    private static object[] AllWaysToSetAPassword(string password) =>
    [
        new RegisterDto { Username = "amal", Email = "amal@example.com", Password = password },
        new ResetPasswordDto { Token = "token", NewPassword = password },
        new AdminResetPasswordDto { NewPassword = password },
    ];

    [Theory]
    [InlineData("abcd1234")]
    [InlineData("Passw0rd!")]
    [InlineData("12345678a")]
    [InlineData("كلمة1234")]
    public void AcceptsEightOrMoreCharactersWithLettersAndNumbers(string password)
    {
        foreach (var dto in AllWaysToSetAPassword(password))
            Assert.True(IsValid(dto), $"{dto.GetType().Name} rejected a password that follows the policy");
    }

    [Theory]
    [InlineData("abc1234")]      // only 7 characters
    [InlineData("abcdefgh")]     // letters only
    [InlineData("12345678")]     // numbers only
    [InlineData("!@#$%^&*")]     // neither
    public void RejectsPasswordsThatBreakThePolicy(string password)
    {
        foreach (var dto in AllWaysToSetAPassword(password))
            Assert.False(IsValid(dto), $"{dto.GetType().Name} accepted a password that breaks the policy");
    }

    [Fact]
    public void StillRejectsPasswordsLongerThanBCryptCanHandle()
    {
        var tooLong = new string('a', 70) + "123";

        foreach (var dto in AllWaysToSetAPassword(tooLong))
            Assert.False(IsValid(dto));
    }

    [Fact]
    public void ReportsOneClearMessageForAWeakPassword()
    {
        var dto = new ResetPasswordDto { Token = "token", NewPassword = "abcdefgh" };
        var results = new List<ValidationResult>();

        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);

        var message = Assert.Single(results).ErrorMessage;
        Assert.Equal("Password must be at least 8 characters and contain both letters and numbers", message);
    }
}
