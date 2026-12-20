using System.ComponentModel.DataAnnotations;
using Timelimit.Application.Contracts.Auth;

namespace Timelimit.Tests.Unit;

public class UsernameValidationTests
{
    private static List<ValidationResult> ValidateRegister(string userName)
    {
        var dto = new RegisterRequestDto
        {
            UserName = userName,
            Email = "tester@example.com",
            FullName = "Test User",
            Password = "Abcdef1@",
            ConfirmPassword = "Abcdef1@"
        };

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), results, validateAllProperties: true);
        return results.Where(r => r.MemberNames.Contains(nameof(RegisterRequestDto.UserName))).ToList();
    }

    [Theory]
    [InlineData("user123")] // 7 chars
    [InlineData("a")]
    [InlineData("")]
    public void AC01_Username_ShorterThan8Chars_ShouldFail(string userName)
    {
        var errors = ValidateRegister(userName);
        Assert.NotEmpty(errors);
    }

    [Theory]
    [InlineData("user1234")] // exactly 8 chars
    [InlineData("john.doe!")] // non-whitespace symbol allowed
    [InlineData("user_1234@domain")]
    [InlineData("12345678901234567890123456789012345678901234567890")] // exactly 50 chars
    public void AC02_Username_8To50NonWhitespaceChars_ShouldPass(string userName)
    {
        var errors = ValidateRegister(userName);
        Assert.Empty(errors);
    }

    [Fact]
    public void AC03_Username_LongerThan50Chars_ShouldFail()
    {
        var tooLong = new string('a', 51);
        var errors = ValidateRegister(tooLong);
        Assert.NotEmpty(errors);
    }

    [Theory]
    [InlineData("user 1234")]
    [InlineData("user\t1234")]
    [InlineData("user\n1234")]
    [InlineData(" user1234")]
    [InlineData("user1234 ")]
    public void AC04_Username_ContainingWhitespace_ShouldFail(string userName)
    {
        var errors = ValidateRegister(userName);
        Assert.NotEmpty(errors);
    }
}
