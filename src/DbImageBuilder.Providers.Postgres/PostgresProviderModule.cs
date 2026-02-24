using DbImageBuilder.Abstractions.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace DbImageBuilder.Providers.Postgres;

public sealed class PostgresProviderModule : IDbImageProviderModule
{
    public void Register(IServiceCollection services)
        => services.AddDbImagePostgresProvider();
}