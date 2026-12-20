using Timelimit.Application.Contracts.Auth;
using Timelimit.Application.Contracts.Common;
using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Application.Auth;

public class AuthAppService(
    IIdentityAuthGateway identityGateway,
    ITokenIssuer tokenIssuer) : IAuthAppService
{
    public async Task<AuthResponseDto> RegisterAsync(
        RegisterRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            throw new AuthException(
                AuthConstants.ErrorCodes.PasswordMismatch,
                "Passwords do not match.",
                statusCode: 400);
        }

        if (await identityGateway.UserNameExistsAsync(request.UserName, cancellationToken))
        {
            throw new AuthException(
                AuthConstants.ErrorCodes.DuplicateUsername,
                "Username is already taken.",
                statusCode: 409);
        }

        if (await identityGateway.EmailExistsAsync(request.Email, cancellationToken))
        {
            throw new AuthException(
                AuthConstants.ErrorCodes.DuplicateEmail,
                "Email is already registered.",
                statusCode: 409);
        }

        var createResult = await identityGateway.CreateUserAsync(
            request.UserName,
            request.Email,
            request.FullName.Trim(),
            request.Password,
            AuthConstants.Roles.User,
            cancellationToken);

        if (!createResult.Succeeded || createResult.User is null)
        {
            var statusCode = createResult.ErrorCode is AuthConstants.ErrorCodes.DuplicateUsername
                or AuthConstants.ErrorCodes.DuplicateEmail
                ? 409
                : 400;

            throw new AuthException(
                createResult.ErrorCode ?? AuthConstants.ErrorCodes.RegistrationFailed,
                createResult.ErrorMessage ?? "Registration failed.",
                statusCode,
                createResult.ValidationErrors);
        }

        var tokens = await tokenIssuer.IssueTokensAsync(
            createResult.User,
            request.RememberMe,
            cancellationToken);

        return MapToResponse(tokens, request.RememberMe, createResult.User);
    }

    public async Task<AuthResponseDto> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var result = await identityGateway.VerifyPasswordAsync(
            request.UserNameOrEmail.Trim(),
            request.Password,
            cancellationToken);

        switch (result.Outcome)
        {
            case PasswordCheckOutcome.Disabled:
                throw new AuthException(
                    AuthConstants.ErrorCodes.AccountDisabled,
                    "This account has been disabled.",
                    statusCode: 403);

            case PasswordCheckOutcome.LockedOut:
                throw new AuthException(
                    AuthConstants.ErrorCodes.AccountLocked,
                    "Account is locked due to multiple failed login attempts. Please try again later.",
                    statusCode: 423);

            case PasswordCheckOutcome.InvalidCredentials:
            default:
                if (result.User is null || result.Outcome != PasswordCheckOutcome.Success)
                {
                    throw new AuthException(
                        AuthConstants.ErrorCodes.InvalidCredentials,
                        "Invalid username/email or password.",
                        statusCode: 401);
                }
                break;
        }

        var tokens = await tokenIssuer.IssueTokensAsync(
            result.User,
            request.RememberMe,
            cancellationToken);

        return MapToResponse(tokens, request.RememberMe, result.User);
    }

    public async Task<AuthResponseDto> RefreshAsync(
        RefreshTokenRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var userId = await tokenIssuer.ValidateAndRevokeRefreshTokenAsync(
            request.RefreshToken,
            cancellationToken);

        if (userId is null)
        {
            throw new AuthException(
                AuthConstants.ErrorCodes.InvalidRefreshToken,
                "Refresh token is invalid or expired.",
                statusCode: 401);
        }

        var isActive = await identityGateway.IsUserActiveAsync(userId.Value, cancellationToken);
        if (!isActive)
        {
            throw new AuthException(
                AuthConstants.ErrorCodes.AccountDisabled,
                "This account has been disabled.",
                statusCode: 403);
        }

        var user = await identityGateway.GetUserByIdAsync(userId.Value, cancellationToken)
            ?? throw new AuthException(
                AuthConstants.ErrorCodes.InvalidRefreshToken,
                "User associated with refresh token was not found.",
                statusCode: 401);

        var tokens = await tokenIssuer.IssueTokensAsync(
            user,
            rememberMe: true,
            cancellationToken);

        return MapToResponse(tokens, rememberMe: true, user);
    }

    public async Task LogoutAsync(
        LogoutRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            await tokenIssuer.RevokeRefreshTokenAsync(request.RefreshToken, cancellationToken);
        }
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await identityGateway.GetUserByIdAsync(userId, cancellationToken)
            ?? throw new AuthException(
                AuthConstants.ErrorCodes.InvalidCredentials,
                "User was not found.",
                statusCode: 401);

        if (!await identityGateway.IsUserActiveAsync(userId, cancellationToken))
        {
            throw new AuthException(
                AuthConstants.ErrorCodes.AccountDisabled,
                "This account has been disabled.",
                statusCode: 403);
        }

        return user;
    }

    private static AuthResponseDto MapToResponse(
        IssuedTokenResult tokens,
        bool rememberMe,
        CurrentUserDto user) =>
        new(
            AccessToken: tokens.AccessToken,
            TokenType: "Bearer",
            ExpiresAtUtc: tokens.ExpiresAtUtc,
            RefreshToken: tokens.RefreshToken,
            RefreshTokenExpiresAtUtc: tokens.RefreshTokenExpiresAtUtc,
            RememberMe: rememberMe,
            User: user);
}
