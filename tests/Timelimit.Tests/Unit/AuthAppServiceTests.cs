using Timelimit.Application.Auth;
using Timelimit.Application.Contracts.Auth;
using Timelimit.Application.Contracts.Common;
using Timelimit.Domain.Shared.Constants;

namespace Timelimit.Tests.Unit;

public class AuthAppServiceTests
{
    private readonly FakeIdentityAuthGateway _identity = new();
    private readonly FakeTokenIssuer _tokenIssuer = new();
    private readonly AuthAppService _sut;

    public AuthAppServiceTests()
    {
        _sut = new AuthAppService(_identity, _tokenIssuer);
    }

    [Fact]
    public async Task AC13_Register_MismatchedConfirmPassword_ThrowsBadRequest()
    {
        var req = CreateRegisterRequest(confirmPassword: "Different1@");
        var ex = await Assert.ThrowsAsync<AuthException>(() => _sut.RegisterAsync(req));
        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(AuthConstants.ErrorCodes.PasswordMismatch, ex.Code);
    }

    [Fact]
    public async Task AC13_Register_DuplicateUsername_ThrowsConflict()
    {
        _identity.ExistingUserNames.Add("validuser1");
        var ex = await Assert.ThrowsAsync<AuthException>(() => _sut.RegisterAsync(CreateRegisterRequest()));
        Assert.Equal(409, ex.StatusCode);
        Assert.Equal(AuthConstants.ErrorCodes.DuplicateUsername, ex.Code);
    }

    [Fact]
    public async Task AC13_Register_DuplicateEmail_ThrowsConflict()
    {
        _identity.ExistingEmails.Add("user@example.com");
        var ex = await Assert.ThrowsAsync<AuthException>(() => _sut.RegisterAsync(CreateRegisterRequest()));
        Assert.Equal(409, ex.StatusCode);
        Assert.Equal(AuthConstants.ErrorCodes.DuplicateEmail, ex.Code);
    }

    [Fact]
    public async Task AC14_Register_AssignsUserRole_AndAutoLogsIn()
    {
        var req = CreateRegisterRequest(rememberMe: false);
        var response = await _sut.RegisterAsync(req);

        Assert.Equal("User", _identity.LastAssignedRole);
        Assert.Equal("Bearer", response.TokenType);
        Assert.NotEmpty(response.AccessToken);
        Assert.Equal(req.UserName, response.User.UserName);
        Assert.Contains(AuthConstants.Roles.User, response.User.Roles);
        Assert.Null(response.RefreshToken);
        Assert.False(response.RememberMe);
    }

    [Fact]
    public async Task AC15_AC18_Login_WithRememberMeTrue_ReturnsRefreshToken()
    {
        _identity.VerifyResult = new PasswordVerificationResult(
            PasswordCheckOutcome.Success,
            User: SampleUser());

        var response = await _sut.LoginAsync(new LoginRequestDto
        {
            UserNameOrEmail = "validuser1",
            Password = "Abcdef1@",
            RememberMe = true
        });

        Assert.True(response.RememberMe);
        Assert.NotNull(response.RefreshToken);
        Assert.NotNull(response.RefreshTokenExpiresAtUtc);
        Assert.True(response.RefreshTokenExpiresAtUtc > DateTimeOffset.UtcNow.AddDays(29));
    }

    [Fact]
    public async Task AC15_AC19_Login_WithRememberMeFalse_ReturnsNoRefreshToken()
    {
        _identity.VerifyResult = new PasswordVerificationResult(
            PasswordCheckOutcome.Success,
            User: SampleUser());

        var response = await _sut.LoginAsync(new LoginRequestDto
        {
            UserNameOrEmail = "user@example.com",
            Password = "Abcdef1@",
            RememberMe = false
        });

        Assert.False(response.RememberMe);
        Assert.Null(response.RefreshToken);
        Assert.Null(response.RefreshTokenExpiresAtUtc);
        Assert.True(response.ExpiresAtUtc > DateTimeOffset.UtcNow.AddMinutes(55));
    }

    [Fact]
    public async Task AC16_Login_InvalidCredentials_Throws401()
    {
        _identity.VerifyResult = new PasswordVerificationResult(PasswordCheckOutcome.InvalidCredentials);

        var ex = await Assert.ThrowsAsync<AuthException>(() => _sut.LoginAsync(new LoginRequestDto
        {
            UserNameOrEmail = "validuser1",
            Password = "WrongPassword1@"
        }));

        Assert.Equal(401, ex.StatusCode);
        Assert.Equal(AuthConstants.ErrorCodes.InvalidCredentials, ex.Code);
    }

    [Fact]
    public async Task AC16_Login_InactiveAccount_Throws403()
    {
        _identity.VerifyResult = new PasswordVerificationResult(PasswordCheckOutcome.Disabled);

        var ex = await Assert.ThrowsAsync<AuthException>(() => _sut.LoginAsync(new LoginRequestDto
        {
            UserNameOrEmail = "validuser1",
            Password = "Abcdef1@"
        }));

        Assert.Equal(403, ex.StatusCode);
        Assert.Equal(AuthConstants.ErrorCodes.AccountDisabled, ex.Code);
    }

    [Fact]
    public async Task AC17_Login_LockedOut_Throws423()
    {
        _identity.VerifyResult = new PasswordVerificationResult(
            PasswordCheckOutcome.LockedOut,
            LockoutEndUtc: DateTimeOffset.UtcNow.AddMinutes(15));

        var ex = await Assert.ThrowsAsync<AuthException>(() => _sut.LoginAsync(new LoginRequestDto
        {
            UserNameOrEmail = "validuser1",
            Password = "WrongPassword1@"
        }));

        Assert.Equal(423, ex.StatusCode);
        Assert.Equal(AuthConstants.ErrorCodes.AccountLocked, ex.Code);
    }

    [Fact]
    public async Task AC20_Refresh_ValidToken_RotatesAndRevokesOldToken()
    {
        var user = SampleUser();
        _identity.UsersById[user.Id] = user;
        _tokenIssuer.ValidRefreshTokens["old-refresh"] = user.Id;

        var refreshed = await _sut.RefreshAsync(new RefreshTokenRequestDto { RefreshToken = "old-refresh" });

        Assert.True(refreshed.RememberMe);
        Assert.NotNull(refreshed.RefreshToken);
        Assert.NotEqual("old-refresh", refreshed.RefreshToken);
        Assert.False(_tokenIssuer.ValidRefreshTokens.ContainsKey("old-refresh"));
    }

    [Fact]
    public async Task AC20_Refresh_InvalidOrReusedToken_Throws401()
    {
        var ex = await Assert.ThrowsAsync<AuthException>(
            () => _sut.RefreshAsync(new RefreshTokenRequestDto { RefreshToken = "missing" }));

        Assert.Equal(401, ex.StatusCode);
        Assert.Equal(AuthConstants.ErrorCodes.InvalidRefreshToken, ex.Code);
    }

    [Fact]
    public async Task AC21_Logout_RevokesProvidedRefreshToken()
    {
        _tokenIssuer.ValidRefreshTokens["active-refresh"] = Guid.NewGuid();

        await _sut.LogoutAsync(new LogoutRequestDto { RefreshToken = "active-refresh" });

        Assert.Contains("active-refresh", _tokenIssuer.RevokedTokens);
    }

    [Fact]
    public async Task AC22_GetCurrentUser_ActiveUser_ReturnsUserDto()
    {
        var user = SampleUser();
        _identity.UsersById[user.Id] = user;

        var result = await _sut.GetCurrentUserAsync(user.Id);

        Assert.Equal(user.Id, result.Id);
        Assert.Equal(user.UserName, result.UserName);
        Assert.Equal(user.Email, result.Email);
        Assert.Contains("User", result.Roles);
    }

    private static RegisterRequestDto CreateRegisterRequest(
        string confirmPassword = "Abcdef1@",
        bool rememberMe = false) =>
        new()
        {
            UserName = "validuser1",
            Email = "user@example.com",
            FullName = "Valid User",
            Password = "Abcdef1@",
            ConfirmPassword = confirmPassword,
            RememberMe = rememberMe
        };

    private static CurrentUserDto SampleUser() =>
        new(Guid.NewGuid(), "validuser1", "user@example.com", "Valid User", ["User"]);

    private sealed class FakeIdentityAuthGateway : IIdentityAuthGateway
    {
        public HashSet<string> ExistingUserNames { get; } = [];
        public HashSet<string> ExistingEmails { get; } = [];
        public Dictionary<Guid, CurrentUserDto> UsersById { get; } = [];
        public bool IsActive { get; set; } = true;
        public string? LastAssignedRole { get; private set; }
        public PasswordVerificationResult VerifyResult { get; set; } =
            new(PasswordCheckOutcome.InvalidCredentials);

        public Task<bool> UserNameExistsAsync(string userName, CancellationToken cancellationToken = default)
            => Task.FromResult(ExistingUserNames.Contains(userName));

        public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
            => Task.FromResult(ExistingEmails.Contains(email));

        public Task<IdentityOperationResult> CreateUserAsync(
            string userName,
            string email,
            string fullName,
            string password,
            string role,
            CancellationToken cancellationToken = default)
        {
            LastAssignedRole = role;
            var user = new CurrentUserDto(Guid.NewGuid(), userName, email, fullName, [role]);
            UsersById[user.Id] = user;
            return Task.FromResult(new IdentityOperationResult(true, User: user));
        }

        public Task<PasswordVerificationResult> VerifyPasswordAsync(
            string userNameOrEmail,
            string password,
            CancellationToken cancellationToken = default)
            => Task.FromResult(VerifyResult);

        public Task<CurrentUserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(UsersById.GetValueOrDefault(userId));

        public Task<bool> IsUserActiveAsync(Guid userId, CancellationToken cancellationToken = default)
            => Task.FromResult(IsActive);
    }

    private sealed class FakeTokenIssuer : ITokenIssuer
    {
        public Dictionary<string, Guid> ValidRefreshTokens { get; } = [];
        public List<string> RevokedTokens { get; } = [];

        public Task<IssuedTokenResult> IssueTokensAsync(
            CurrentUserDto user,
            bool rememberMe,
            CancellationToken cancellationToken = default)
        {
            var now = DateTimeOffset.UtcNow;
            var accessExp = now.AddMinutes(AuthConstants.TokenLifetimes.AccessTokenMinutes);
            string? refresh = null;
            DateTimeOffset? refreshExp = null;

            if (rememberMe)
            {
                refresh = $"refresh-{Guid.NewGuid():N}";
                refreshExp = now.AddDays(AuthConstants.TokenLifetimes.RefreshTokenDays);
                ValidRefreshTokens[refresh] = user.Id;
            }

            return Task.FromResult(new IssuedTokenResult("access-jwt", accessExp, refresh, refreshExp));
        }

        public Task<Guid?> ValidateAndRevokeRefreshTokenAsync(
            string refreshToken,
            CancellationToken cancellationToken = default)
        {
            if (!ValidRefreshTokens.Remove(refreshToken, out var userId))
            {
                return Task.FromResult<Guid?>(null);
            }

            RevokedTokens.Add(refreshToken);
            return Task.FromResult<Guid?>(userId);
        }

        public Task RevokeRefreshTokenAsync(
            string refreshToken,
            CancellationToken cancellationToken = default)
        {
            ValidRefreshTokens.Remove(refreshToken);
            RevokedTokens.Add(refreshToken);
            return Task.CompletedTask;
        }
    }
}
