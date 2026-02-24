using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Core.Preflight;
using DbImageBuilder.EfCore;

namespace DbImageBuilder.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDbImageGenerator<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<DbImageDiscoveryOptions>? configureDiscovery = null)
        where TContext : DbContext
    {
        services.Configure<DbImageOptions>(configuration.GetSection("DbImage"));

        services.AddSingleton<IPreflightCheck, DockerRunningPreflightCheck>();
        services.AddSingleton<ISchemaCreator<TContext>, EfSchemaCreator<TContext>>();
        services.AddSingleton<IDbImageGenerator<TContext>, DbImageGenerator<TContext>>();

        var discovery = new DbImageDiscoveryOptions();
        configureDiscovery?.Invoke(discovery);

        ProviderDiscovery.DiscoverAndRegisterProviders(services, discovery);

        return services;
    }
}