using Timelimit.Authentication.Services;
using Timelimit.Domain.Identity;

namespace Timelimit.Tests.Unit;

public class StrictPasswordValidatorTests
{
    private readonly StrictPasswordValidator _validator = new();
    private readonly ApplicationUser _dummyUser = new() { UserName = "validuser1" };

    [Theory]
    [InlineData("Ab1@xyz")] // 7 chars
    [InlineData("A1@a")]
    [InlineData("")]
    public async Task AC05_Password_ShorterThan8Chars_ShouldFail(string password)
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, password);
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AC06_Password_LongerThan16Chars_ShouldFail()
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, "Ab1@abcdef1234567"); // 17 chars
        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData("Abcdef1@")] // 8 chars, @
    [InlineData("Abcdef1-")] // 8 chars, -
    [InlineData("Abcdef1.")] // 8 chars, .
    [InlineData("A1b2c3d4@-.12345")] // 16 chars, all 3 allowed symbols
    public async Task AC07_Password_Valid8To16WithAllowedSymbol_ShouldPass(string password)
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, password);
        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task AC08_Password_MissingUppercase_ShouldFail()
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, "abcdef1@");
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AC09_Password_MissingLowercase_ShouldFail()
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, "ABCDEF1@");
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AC10_Password_MissingDigit_ShouldFail()
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, "Abcdefg@");
        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task AC11_Password_MissingAllowedSymbol_ShouldFail()
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, "Abcdef12");
        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData("Abcdef1!")]
    [InlineData("Abcdef1#")]
    [InlineData("Abcdef1$")]
    [InlineData("Abcdef1%")]
    [InlineData("Abcdef1*")]
    [InlineData("Abcdef1_")]
    [InlineData("Abcdef1@!")] // contains allowed + disallowed symbol
    [InlineData("Abc ef1@")] // contains whitespace
    public async Task AC12_Password_WithDisallowedSymbolOrWhitespace_ShouldFail(string password)
    {
        var result = await _validator.ValidateAsync(null!, _dummyUser, password);
        Assert.False(result.Succeeded);
    }
}
