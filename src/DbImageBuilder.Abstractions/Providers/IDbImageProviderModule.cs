using Microsoft.Extensions.DependencyInjection;

namespace DbImageBuilder.Abstractions.Providers;

public interface IDbImageProviderModule
{
    void Register(IServiceCollection services);
}