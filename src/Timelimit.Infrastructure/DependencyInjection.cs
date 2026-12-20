using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Timelimit.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register external adapters (document parsers, chunkers, embeddings, vector store, LLM, storage) here.
        return services;
    }
}
