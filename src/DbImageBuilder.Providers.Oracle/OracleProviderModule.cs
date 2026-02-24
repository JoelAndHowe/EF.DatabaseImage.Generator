using DbImageBuilder.Abstractions.Providers;
using DbImageBuilder.Providers.Oracle;
using Microsoft.Extensions.DependencyInjection;

namespace DbImageBuilder.EfCore;

public sealed class OracleProviderModule : IDbImageProviderModule
{
    public void Register(IServiceCollection services)
        => services.AddDbImageOracleProvider();
}