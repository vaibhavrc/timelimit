namespace Timelimit.Application.Contracts.Auth;

public interface ITokenIssuer
{
    Task<IssuedTokenResult> IssueTokensAsync(
        CurrentUserDto user,
        bool rememberMe,
        CancellationToken cancellationToken = default);

    Task<Guid?> ValidateAndRevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);

    Task RevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default);
}
