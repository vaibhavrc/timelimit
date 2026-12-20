using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using Timelimit.Application.Contracts.Auth;
using Timelimit.Authentication.Options;
using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Authentication.Services;

public class OpenIddictTokenIssuer(
    IOptionsMonitor<OpenIddictServerOptions> serverOptionsMonitor,
    IOptions<OpenIddictSettings> settingsOptions,
    IOpenIddictTokenManager tokenManager,
    IOpenIddictApplicationManager applicationManager) : ITokenIssuer
{
    public async Task<IssuedTokenResult> IssueTokensAsync(
        CurrentUserDto user,
        bool rememberMe,
        CancellationToken cancellationToken = default)
    {
        var now = DateTimeOffset.UtcNow;
        var accessExpiresAtUtc = now.AddMinutes(AuthConstants.TokenLifetimes.AccessTokenMinutes);

        var accessToken = CreateAccessToken(user, now, accessExpiresAtUtc);

        string? refreshToken = null;
        DateTimeOffset? refreshExpiresAtUtc = null;

        if (rememberMe)
        {
            refreshExpiresAtUtc = now.AddDays(AuthConstants.TokenLifetimes.RefreshTokenDays);
            refreshToken = await CreateRefreshTokenAsync(user.Id, now, refreshExpiresAtUtc.Value, cancellationToken);
        }

        return new IssuedTokenResult(
            accessToken,
            accessExpiresAtUtc,
            refreshToken,
            refreshExpiresAtUtc);
    }

    public async Task<Guid?> ValidateAndRevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return null;
        }

        var tokenHash = ComputeSha256Hex(refreshToken);
        var storedToken = await tokenManager.FindByReferenceIdAsync(tokenHash, cancellationToken);
        if (storedToken is null)
        {
            return null;
        }

        var status = await tokenManager.GetStatusAsync(storedToken, cancellationToken);
        if (!string.Equals(status, OpenIddictConstants.Statuses.Valid, StringComparison.Ordinal))
        {
            return null;
        }

        var expiration = await tokenManager.GetExpirationDateAsync(storedToken, cancellationToken);
        if (expiration is null || expiration.Value <= DateTimeOffset.UtcNow)
        {
            await tokenManager.TryRevokeAsync(storedToken, cancellationToken);
            return null;
        }

        var subject = await tokenManager.GetSubjectAsync(storedToken, cancellationToken);
        await tokenManager.TryRevokeAsync(storedToken, cancellationToken);

        return Guid.TryParse(subject, out var userId) ? userId : null;
    }

    public async Task RevokeRefreshTokenAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var tokenHash = ComputeSha256Hex(refreshToken);
        var storedToken = await tokenManager.FindByReferenceIdAsync(tokenHash, cancellationToken);
        if (storedToken is not null)
        {
            await tokenManager.TryRevokeAsync(storedToken, cancellationToken);
        }
    }

    private string CreateAccessToken(
        CurrentUserDto user,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        var serverOptions = serverOptionsMonitor.CurrentValue;
        var signingCredentials = serverOptions.SigningCredentials.FirstOrDefault()
            ?? throw new InvalidOperationException("No OpenIddict signing credentials are configured.");

        var issuer = serverOptions.Issuer?.AbsoluteUri ?? settingsOptions.Value.Issuer;

        var claims = new List<Claim>
        {
            new(OpenIddictConstants.Claims.Subject, user.Id.ToString()),
            new(OpenIddictConstants.Claims.Name, user.UserName),
            new(OpenIddictConstants.Claims.Email, user.Email),
            new("full_name", user.FullName),
            new(OpenIddictConstants.Claims.JwtId, Guid.NewGuid().ToString()),
            new("oi_tkn_id", Guid.NewGuid().ToString()),
            new("oi_scp", AuthConstants.Scopes.Api),
            new(OpenIddictConstants.Claims.Scope,
                $"{OpenIddictConstants.Scopes.OpenId} {OpenIddictConstants.Scopes.Profile} {OpenIddictConstants.Scopes.Email} {AuthConstants.Scopes.Api}")
        };

        foreach (var role in user.Roles)
        {
            claims.Add(new Claim(OpenIddictConstants.Claims.Role, role));
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = AuthConstants.Resources.Api,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = issuedAtUtc.UtcDateTime,
            NotBefore = issuedAtUtc.UtcDateTime,
            Expires = expiresAtUtc.UtcDateTime,
            TokenType = OpenIddictConstants.JsonWebTokenTypes.AccessToken,
            SigningCredentials = signingCredentials
        };

        var handler = new JsonWebTokenHandler();
        return handler.CreateToken(descriptor);
    }

    private async Task<string> CreateRefreshTokenAsync(
        Guid userId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc,
        CancellationToken cancellationToken)
    {
        var rawBytes = RandomNumberGenerator.GetBytes(32);
        var rawToken = Base64UrlEncoder.Encode(rawBytes);
        var tokenHash = ComputeSha256Hex(rawToken);

        var application = await applicationManager.FindByClientIdAsync(
            settingsOptions.Value.AngularClientId,
            cancellationToken);

        var descriptor = new OpenIddictTokenDescriptor
        {
            ApplicationId = application is not null
                ? await applicationManager.GetIdAsync(application, cancellationToken)
                : null,
            CreationDate = createdAtUtc,
            ExpirationDate = expiresAtUtc,
            ReferenceId = tokenHash,
            Status = OpenIddictConstants.Statuses.Valid,
            Subject = userId.ToString(),
            Type = OpenIddictConstants.TokenTypes.RefreshToken
        };

        await tokenManager.CreateAsync(descriptor, cancellationToken);
        return rawToken;
    }

    private static string ComputeSha256Hex(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(bytes);
    }
}
