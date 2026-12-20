namespace Timelimit.Application.Contracts.Auth;

public enum PasswordCheckOutcome
{
    Success,
    InvalidCredentials,
    LockedOut,
    Disabled
}

public record IdentityOperationResult(
    bool Succeeded,
    CurrentUserDto? User = null,
    string? ErrorCode = null,
    string? ErrorMessage = null,
    IDictionary<string, string[]>? ValidationErrors = null);

public record PasswordVerificationResult(
    PasswordCheckOutcome Outcome,
    CurrentUserDto? User = null,
    DateTimeOffset? LockoutEndUtc = null);

public interface IIdentityAuthGateway
{
    Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);
    Task<IdentityOperationResult> CreateUserAsync(
        string userName,
        string email,
        string fullName,
        string password,
        string role,
        CancellationToken cancellationToken = default);
    Task<PasswordVerificationResult> VerifyPasswordAsync(
        string userNameOrEmail,
        string password,
        CancellationToken cancellationToken = default);
    Task<CurrentUserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<bool> IsUserActiveAsync(Guid userId, CancellationToken cancellationToken = default);
}
