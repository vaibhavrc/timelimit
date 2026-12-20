using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using OpenIddict.Validation.AspNetCore;
using Timelimit.Application.Contracts.Auth;
using Timelimit.Authentication.Options;
using Timelimit.Authentication.Seeding;
using Timelimit.Authentication.Services;
using Timelimit.Domain.Identity;
using Timelimit.Domain.Shared.Constants;
using Timelimit.EFCore.Context;

namespace Timelimit.Authentication.Extensions;

public static class AuthenticationServiceCollectionExtensions
{
    public static IServiceCollection AddAuthenticationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        bool isDevelopment)
    {
        var openIddictSettings = configuration
            .GetSection(OpenIddictSettings.SectionName)
            .Get<OpenIddictSettings>() ?? new OpenIddictSettings();

        services.Configure<OpenIddictSettings>(
            configuration.GetSection(OpenIddictSettings.SectionName));

        services.AddIdentity<ApplicationUser, ApplicationRole>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = AuthConstants.Validation.PasswordMinLength;

            // Allow any non-whitespace character; DTO regex enforces 8-50 non-whitespace chars.
            options.User.AllowedUserNameCharacters = string.Empty;
            options.User.RequireUniqueEmail = true;

            options.SignIn.RequireConfirmedEmail = false;

            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = AuthConstants.Lockout.MaxFailedAccessAttempts;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(AuthConstants.Lockout.DurationMinutes);
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders()
        .AddPasswordValidator<StrictPasswordValidator>();

        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = OpenIddictValidationAspNetCoreDefaults.AuthenticationScheme;
        });

        services.AddOpenIddict()
            .AddCore(options =>
            {
                options.UseEntityFrameworkCore()
                    .UseDbContext<ApplicationDbContext>();
            })
            .AddServer(options =>
            {
                if (Uri.TryCreate(openIddictSettings.Issuer, UriKind.Absolute, out var issuerUri))
                {
                    options.SetIssuer(issuerUri);
                }

                options.SetAuthorizationEndpointUris("connect/authorize")
                    .SetTokenEndpointUris("connect/token")
                    .SetEndSessionEndpointUris("connect/logout")
                    .SetUserInfoEndpointUris("connect/userinfo");

                options.AllowAuthorizationCodeFlow()
                    .RequireProofKeyForCodeExchange()
                    .AllowRefreshTokenFlow();

                options.SetAccessTokenLifetime(TimeSpan.FromMinutes(AuthConstants.TokenLifetimes.AccessTokenMinutes))
                    .SetRefreshTokenLifetime(TimeSpan.FromDays(AuthConstants.TokenLifetimes.RefreshTokenDays))
                    .DisableAccessTokenEncryption();

                options.RegisterScopes(
                    OpenIddictConstants.Scopes.OpenId,
                    OpenIddictConstants.Scopes.Profile,
                    OpenIddictConstants.Scopes.Email,
                    OpenIddictConstants.Scopes.OfflineAccess,
                    AuthConstants.Scopes.Api);

                if (isDevelopment)
                {
                    options.AddDevelopmentEncryptionCertificate()
                        .AddDevelopmentSigningCertificate();
                }
                else
                {
                    // Production: configure persistent X.509 certificates from a secure store before deploying.
                    options.AddEphemeralEncryptionKey()
                        .AddEphemeralSigningKey();
                }

                options.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough()
                    .EnableEndSessionEndpointPassthrough()
                    .EnableUserInfoEndpointPassthrough()
                    .DisableTransportSecurityRequirement();
            })
            .AddValidation(options =>
            {
                options.UseLocalServer();
                options.UseAspNetCore();
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthConstants.Policies.RequireAdmin, policy =>
                policy.RequireAuthenticatedUser().RequireRole(AuthConstants.Roles.Admin))
            .AddPolicy(AuthConstants.Policies.RequireUser, policy =>
                policy.RequireAuthenticatedUser().RequireRole(AuthConstants.Roles.User, AuthConstants.Roles.Admin));

        services.AddScoped<IIdentityAuthGateway, IdentityAuthGateway>();
        services.AddScoped<ITokenIssuer, OpenIddictTokenIssuer>();

        services.AddHostedService<OpenIddictDataSeeder>();

        return services;
    }
}
