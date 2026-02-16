using Microsoft.Extensions.DependencyInjection;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;

namespace DbImageBuilder.Core;

public sealed class ProviderServiceResolver<TService> : IProviderServiceResolver<TService>
{
    private readonly IServiceProvider _sp;

    public ProviderServiceResolver(IServiceProvider sp) => _sp = sp;

    public TService Resolve(DbImageProvider provider)
    {
        var all = _sp.GetServices<TService>();

        foreach (var svc in all)
        {
            if (svc is IProviderBound bound && bound.Provider == provider)
                return svc;
        }

        throw new InvalidOperationException($"No {typeof(TService).Name} registered for {provider}.");
    }
}