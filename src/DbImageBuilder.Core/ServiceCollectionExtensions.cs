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
    /// <summary>
    /// Registers the DbImage generator pipeline for a given EF DbContext.
    /// </summary>
    public static IServiceCollection AddDbImageGenerator<TContext>(
        this IServiceCollection services,
        IConfiguration configuration)
        where TContext : DbContext
    {
        // --------------------------------------------------
        // Bind DbImageOptions from appsettings.json
        // --------------------------------------------------
        services.Configure<DbImageOptions>(
            configuration.GetSection("DbImage"));

        // --------------------------------------------------
        // Preflight checks
        // --------------------------------------------------
        services.AddSingleton<IPreflightCheck, DockerRunningPreflightCheck>();

        // --------------------------------------------------
        // EF schema creation
        // --------------------------------------------------
        services.AddSingleton<ISchemaCreator<TContext>, EfSchemaCreator<TContext>>();

        // --------------------------------------------------
        // Generator
        // --------------------------------------------------
        services.AddSingleton<IDbImageGenerator<TContext>, DbImageGenerator<TContext>>();

        return services;
    }
}
