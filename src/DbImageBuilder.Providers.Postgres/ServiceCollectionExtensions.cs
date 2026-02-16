using Microsoft.Extensions.DependencyInjection;
using DbImageBuilder.Abstractions;

namespace DbImageBuilder.Providers.Postgres;


public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDbImagePostgresProvider(this IServiceCollection services)
    {
        services.AddSingleton<IDatabaseImagePuller, PostgresImagePuller>();
        services.AddSingleton<IDatabaseContainerRunner, PostgresDatabaseContainerRunner>();
        services.AddSingleton<IDatabaseReadinessCheck, PostgresReadinessCheck>();
        services.AddSingleton<IDbContextOptionsConfigurator, PostgresDbContextOptionsConfigurator>();
        services.AddSingleton<IConnectionStringProvider, PostgresConnectionStringProvider>();
        services.AddSingleton<IDatabaseExporter, PostgresDatabaseExporter>();
        services.AddSingleton<IDatabaseImageBuilder, PostgresDatabaseImageBuilder>();

        return services;
    }
}