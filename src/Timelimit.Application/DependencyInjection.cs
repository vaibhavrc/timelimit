using Microsoft.Extensions.DependencyInjection;
using Timelimit.Application.Auth;
using Timelimit.Application.Contracts.Auth;

namespace Timelimit.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthAppService, AuthAppService>();
        return services;
    }
}
