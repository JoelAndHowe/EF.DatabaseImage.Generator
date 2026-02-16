using Microsoft.Extensions.DependencyInjection;
using DbImageBuilder.Abstractions;

namespace DbImageBuilder.Providers.Oracle;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDbImageOracleProvider(this IServiceCollection services)
    {
        services.AddSingleton<IDatabaseImagePuller, OracleImagePuller>();
        services.AddSingleton<IDatabaseContainerRunner, OracleDatabaseContainerRunner>();
        services.AddSingleton<IDatabaseReadinessCheck, OracleReadinessCheck>();
        services.AddSingleton<IDbContextOptionsConfigurator, OracleDbContextOptionsConfigurator>();
        services.AddSingleton<IConnectionStringProvider, OracleConnectionStringProvider>();
        services.AddSingleton<IDatabaseExporter, OracleDatabaseExporter>();
        services.AddSingleton<IDatabaseImageBuilder, OracleDatabaseImageBuilder>();

        return services;
    }
}