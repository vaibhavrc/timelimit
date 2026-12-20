using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using Timelimit.Authentication.Options;
using Timelimit.Domain.Identity;
using Timelimit.Domain.Shared.Constants;
using Timelimit.EFCore.Context;

namespace Timelimit.Authentication.Seeding;

public class OpenIddictDataSeeder(
    IServiceProvider serviceProvider,
    IOptions<OpenIddictSettings> settingsOptions,
    ILogger<OpenIddictDataSeeder> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        try
        {
            if (!await dbContext.Database.CanConnectAsync(cancellationToken))
            {
                logger.LogWarning(
                    "Database is not reachable yet. Skipping OpenIddict & role seeding. Run EF Core migrations first.");
                return;
            }

            var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
            if (pendingMigrations.Any())
            {
                logger.LogWarning(
                    "Database has pending EF Core migrations. Skipping OpenIddict & role seeding until migrations are applied.");
                return;
            }

            await SeedRolesAsync(scope.ServiceProvider);
            await SeedScopesAsync(scope.ServiceProvider, cancellationToken);
            await SeedClientsAsync(scope.ServiceProvider, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex,
                "OpenIddict data seeding skipped during startup. Ensure LocalDB is running and migrations are applied.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task SeedRolesAsync(IServiceProvider scopedProvider)
    {
        var roleManager = scopedProvider.GetRequiredService<RoleManager<ApplicationRole>>();

        string[] roles = [AuthConstants.Roles.Admin, AuthConstants.Roles.User];
        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole
                {
                    Id = Guid.NewGuid(),
                    Name = roleName,
                    Description = $"{roleName} role"
                });
            }
        }
    }

    private static async Task SeedScopesAsync(IServiceProvider scopedProvider, CancellationToken cancellationToken)
    {
        var scopeManager = scopedProvider.GetRequiredService<IOpenIddictScopeManager>();

        if (await scopeManager.FindByNameAsync(AuthConstants.Scopes.Api, cancellationToken) is null)
        {
            await scopeManager.CreateAsync(new OpenIddictScopeDescriptor
            {
                Name = AuthConstants.Scopes.Api,
                DisplayName = "Timelimit RAG API",
                Resources = { "timelimit-api" }
            }, cancellationToken);
        }
    }

    private async Task SeedClientsAsync(IServiceProvider scopedProvider, CancellationToken cancellationToken)
    {
        var appManager = scopedProvider.GetRequiredService<IOpenIddictApplicationManager>();
        var settings = settingsOptions.Value;

        if (await appManager.FindByClientIdAsync(settings.AngularClientId, cancellationToken) is not null)
        {
            return;
        }

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = settings.AngularClientId,
            DisplayName = "Timelimit Angular SPA",
            ClientType = OpenIddictConstants.ClientTypes.Public,
            Permissions =
            {
                OpenIddictConstants.Permissions.Endpoints.Authorization,
                OpenIddictConstants.Permissions.Endpoints.Token,
                OpenIddictConstants.Permissions.Endpoints.EndSession,
                OpenIddictConstants.Permissions.GrantTypes.AuthorizationCode,
                OpenIddictConstants.Permissions.GrantTypes.RefreshToken,
                OpenIddictConstants.Permissions.ResponseTypes.Code,
                OpenIddictConstants.Permissions.Scopes.Email,
                OpenIddictConstants.Permissions.Scopes.Profile,
                OpenIddictConstants.Permissions.Scopes.Roles,
                OpenIddictConstants.Permissions.Prefixes.Scope + AuthConstants.Scopes.Api
            },
            Requirements =
            {
                OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange
            }
        };

        foreach (var uri in settings.AngularRedirectUris)
        {
            descriptor.RedirectUris.Add(new Uri(uri));
        }

        foreach (var uri in settings.AngularPostLogoutRedirectUris)
        {
            descriptor.PostLogoutRedirectUris.Add(new Uri(uri));
        }

        await appManager.CreateAsync(descriptor, cancellationToken);
    }
}
