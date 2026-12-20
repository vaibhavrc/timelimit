using System.ComponentModel.DataAnnotations;
using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Application.Contracts.Auth;

public class RegisterRequestDto
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(
        AuthConstants.Validation.UsernameMaxLength,
        MinimumLength = AuthConstants.Validation.UsernameMinLength,
        ErrorMessage = "Username must be between 8 and 50 characters.")]
    [RegularExpression(
        AuthConstants.Validation.UsernamePattern,
        ErrorMessage = "Username must be 8 to 50 non-whitespace characters.")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Email format is invalid.")]
    [StringLength(AuthConstants.Validation.EmailMaxLength, ErrorMessage = "Email must not exceed 256 characters.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(AuthConstants.Validation.FullNameMaxLength, ErrorMessage = "Full name must not exceed 200 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(
        AuthConstants.Validation.PasswordMaxLength,
        MinimumLength = AuthConstants.Validation.PasswordMinLength,
        ErrorMessage = "Password must be between 8 and 16 characters.")]
    [RegularExpression(
        AuthConstants.Validation.PasswordPattern,
        ErrorMessage = "Password must be 8-16 characters with at least 1 uppercase letter, 1 lowercase letter, 1 number, and 1 symbol from @, -, ., and no other symbols or spaces.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirm password is required.")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class LoginRequestDto
{
    [Required(ErrorMessage = "Username or email is required.")]
    public string UserNameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}

public class RefreshTokenRequestDto
{
    [Required(ErrorMessage = "Refresh token is required.")]
    public string RefreshToken { get; set; } = string.Empty;
}

public class LogoutRequestDto
{
    public string? RefreshToken { get; set; }
}

public record CurrentUserDto(
    Guid Id,
    string UserName,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);

public record AuthResponseDto(
    string AccessToken,
    string TokenType,
    DateTimeOffset ExpiresAtUtc,
    string? RefreshToken,
    DateTimeOffset? RefreshTokenExpiresAtUtc,
    bool RememberMe,
    CurrentUserDto User);

public record IssuedTokenResult(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc,
    string? RefreshToken,
    DateTimeOffset? RefreshTokenExpiresAtUtc);
