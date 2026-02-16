using Microsoft.EntityFrameworkCore;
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

    public DiContextFactory(
        IServiceProvider sp,
        IOptions<DbImageOptions> options,
        IProviderServiceResolver<IDbContextOptionsConfigurator> configResolver)
    {
        _sp = sp;
        _options = options;
        _configResolver = configResolver;
    }

    public TContext Create(string connectionString)
    {
        var opt = _options.Value;

        var builder = new DbContextOptionsBuilder<TContext>();

        var configurator = _configResolver.Resolve(opt.Provider);
        configurator.Configure(builder, connectionString, opt);

        return ActivatorUtilities.CreateInstance<TContext>(_sp, builder.Options);
    }
}