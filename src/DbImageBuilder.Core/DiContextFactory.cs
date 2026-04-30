using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;

namespace DbImageBuilder.Core;

public sealed class DiContextFactory<TContext> : IContextFactory<TContext>
    where TContext : DbContext
{
    private readonly IServiceProvider _sp;
    private readonly IOptions<DbImageOptions> _options;
    private readonly IProviderServiceResolver<IDbContextOptionsConfigurator> _configResolver;
    private readonly IEnumerable<IInterceptor> _interceptors;

    public DiContextFactory(
        IServiceProvider sp,
        IOptions<DbImageOptions> options,
        IProviderServiceResolver<IDbContextOptionsConfigurator> configResolver,
        IEnumerable<IInterceptor> interceptors)
    {
        _sp = sp;
        _options = options;
        _configResolver = configResolver;
        _interceptors = interceptors;
    }

    public TContext Create(string connectionString)
    {
        var opt = _options.Value;
        var builder = new DbContextOptionsBuilder<TContext>();

        var configurator = _configResolver.Resolve(opt.Provider);
        configurator.Configure(builder, connectionString, opt);

        if (_interceptors.Any())
        {
            builder.AddInterceptors(_interceptors);
        }

        return ActivatorUtilities.CreateInstance<TContext>(_sp, builder.Options);
    }
}