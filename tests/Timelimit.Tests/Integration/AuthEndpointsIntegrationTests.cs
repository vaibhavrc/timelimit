using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Timelimit.Application.Contracts.Auth;
using Timelimit.Domain.Identity;
using Timelimit.EFCore.Context;

namespace Timelimit.Tests.Integration;

public class AuthEndpointsIntegrationTests : IClassFixture<AuthApiFactory>
{
    private readonly AuthApiFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointsIntegrationTests(AuthApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateApiClient();
    }

    [Theory]
    [InlineData("short1")] // AC-01: < 8 chars
    [InlineData("bad name1")] // AC-04: contains whitespace
    public async Task AC01_AC04_Register_InvalidUsername_Returns400(string userName)
    {
        var req = NewRegister(userName, $"{Guid.NewGuid():N}@example.com", "Abcdef1@");
        var res = await _client.PostAsJsonAsync("/api/auth/register", req);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Theory]
    [InlineData("Ab1@xy")] // AC-05: < 8
    [InlineData("Ab1@abcdef1234567")] // AC-06: > 16
    [InlineData("abcdef1@")] // AC-08: missing uppercase
    [InlineData("ABCDEF1@")] // AC-09: missing lowercase
    [InlineData("Abcdefg@")] // AC-10: missing digit
    [InlineData("Abcdef12")] // AC-11: missing @-. symbol
    [InlineData("Abcdef1!")] // AC-12: disallowed symbol !
    [InlineData("Abcdef1@!")] // AC-12: contains disallowed symbol along with @
    public async Task AC05_To_AC12_Register_InvalidPassword_Returns400(string password)
    {
        var req = NewRegister($"user_{Guid.NewGuid():N}"[..16], $"{Guid.NewGuid():N}@example.com", password);
        var res = await _client.PostAsJsonAsync("/api/auth/register", req);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task AC02_AC07_AC14_AC19_Register_ValidWithoutRememberMe_Returns201_NoRefreshToken()
    {
        var userName = $"usr.{Guid.NewGuid():N}"[..14];
        var email = $"{Guid.NewGuid():N}@example.com";
        var req = NewRegister(userName, email, "Abcdef1.", rememberMe: false);

        var res = await _client.PostAsJsonAsync("/api/auth/register", req);
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);

        var body = await res.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.AccessToken));
        Assert.Null(body.RefreshToken);
        Assert.Null(body.RefreshTokenExpiresAtUtc);
        Assert.False(body.RememberMe);
        Assert.Contains("User", body.User.Roles);
    }

    [Fact]
    public async Task AC13_Register_DuplicateUser_Returns409()
    {
        var userName = $"dup_{Guid.NewGuid():N}"[..14];
        var email = $"{Guid.NewGuid():N}@example.com";

        var first = await _client.PostAsJsonAsync("/api/auth/register", NewRegister(userName, email, "Abcdef1@"));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var dupUsername = await _client.PostAsJsonAsync(
            "/api/auth/register",
            NewRegister(userName, $"{Guid.NewGuid():N}@example.com", "Abcdef1@"));
        Assert.Equal(HttpStatusCode.Conflict, dupUsername.StatusCode);

        var dupEmail = await _client.PostAsJsonAsync(
            "/api/auth/register",
            NewRegister($"other_{Guid.NewGuid():N}"[..14], email, "Abcdef1@"));
        Assert.Equal(HttpStatusCode.Conflict, dupEmail.StatusCode);
    }

    [Fact]
    public async Task AC15_AC18_AC20_AC21_AC22_FullLifecycle_LoginRefreshLogoutMe()
    {
        var userName = $"life-{Guid.NewGuid():N}"[..14];
        var email = $"{Guid.NewGuid():N}@example.com";
        const string password = "Valid1-Password"; // 15 chars, allowed '-'

        // Register
        var regRes = await _client.PostAsJsonAsync(
            "/api/auth/register",
            NewRegister(userName, email, password, rememberMe: false));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);

        // AC-22: /me without token => 401
        var meNoToken = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meNoToken.StatusCode);

        // AC-15 & AC-18: Login with EMAIL + RememberMe = true => 200 + 30-day refresh token
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            UserNameOrEmail = email,
            Password = password,
            RememberMe = true
        });
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);

        var loginBody = await loginRes.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(loginBody);
        Assert.NotNull(loginBody.RefreshToken);
        Assert.True(loginBody.RefreshTokenExpiresAtUtc > DateTimeOffset.UtcNow.AddDays(29));

        // AC-22: /me with Bearer token => 200
        using var authedClient = _factory.CreateApiClient();
        authedClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loginBody.AccessToken);
        var meRes = await authedClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        var me = await meRes.Content.ReadFromJsonAsync<CurrentUserDto>();
        Assert.NotNull(me);
        Assert.Equal(userName, me.UserName);
        Assert.Equal(email, me.Email);

        // AC-20: Refresh rotates token and revokes old one
        var refreshRes = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequestDto
        {
            RefreshToken = loginBody.RefreshToken
        });
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);
        var refreshedBody = await refreshRes.Content.ReadFromJsonAsync<AuthResponseDto>();
        Assert.NotNull(refreshedBody?.RefreshToken);
        Assert.NotEqual(loginBody.RefreshToken, refreshedBody.RefreshToken);

        // Reusing old refresh token => 401
        var reuseRes = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequestDto
        {
            RefreshToken = loginBody.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, reuseRes.StatusCode);

        // AC-21: Logout revokes new refresh token
        var logoutRes = await _client.PostAsJsonAsync("/api/auth/logout", new LogoutRequestDto
        {
            RefreshToken = refreshedBody.RefreshToken
        });
        Assert.Equal(HttpStatusCode.NoContent, logoutRes.StatusCode);

        var afterLogoutRefresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequestDto
        {
            RefreshToken = refreshedBody.RefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogoutRefresh.StatusCode);
    }

    [Fact]
    public async Task AC16_AC17_Login_FiveFailedAttempts_LocksAccountFor15Minutes()
    {
        var userName = $"lock@{Guid.NewGuid():N}"[..14];
        var email = $"{Guid.NewGuid():N}@example.com";
        const string password = "Abcdef1@";

        var regRes = await _client.PostAsJsonAsync("/api/auth/register", NewRegister(userName, email, password));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);

        for (var i = 1; i <= 4; i++)
        {
            var failRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
            {
                UserNameOrEmail = userName,
                Password = "WrongPassword1@"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, failRes.StatusCode);
        }

        // 5th failed attempt triggers lockout (423 Locked)
        var lockedRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            UserNameOrEmail = userName,
            Password = "WrongPassword1@"
        });
        Assert.Equal(HttpStatusCode.Locked, lockedRes.StatusCode);

        // Even valid password fails while locked out
        var stillLockedRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            UserNameOrEmail = userName,
            Password = password
        });
        Assert.Equal(HttpStatusCode.Locked, stillLockedRes.StatusCode);
    }

    [Fact]
    public async Task AC16_Login_InactiveUser_Returns403()
    {
        var userName = $"inact.{Guid.NewGuid():N}"[..14];
        var email = $"{Guid.NewGuid():N}@example.com";
        const string password = "Abcdef1@";

        var regRes = await _client.PostAsJsonAsync("/api/auth/register", NewRegister(userName, email, password));
        Assert.Equal(HttpStatusCode.Created, regRes.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var user = db.Set<ApplicationUser>().First(u => u.UserName == userName);
            user.IsActive = false;
            await db.SaveChangesAsync();
        }

        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            UserNameOrEmail = userName,
            Password = password
        });
        Assert.Equal(HttpStatusCode.Forbidden, loginRes.StatusCode);
    }

    private static RegisterRequestDto NewRegister(
        string userName,
        string email,
        string password,
        bool rememberMe = false) =>
        new()
        {
            UserName = userName,
            Email = email,
            FullName = "Integration Test User",
            Password = password,
            ConfirmPassword = password,
            RememberMe = rememberMe
        };
}
