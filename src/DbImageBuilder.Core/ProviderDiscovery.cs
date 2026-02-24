using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyModel;
using System.Reflection;
using System.Runtime.Loader;

namespace DbImageBuilder.Core;

internal static class ProviderDiscovery
{
    public static void DiscoverAndRegisterProviders(
        IServiceCollection services,
        DbImageDiscoveryOptions options)
    {
        if (options.LoadAssembliesFromDependencyContext)
            LoadProviderAssemblies(options.ProviderAssemblyPrefix);

        var assemblies = AppDomain.CurrentDomain.GetAssemblies();

        var moduleTypes = assemblies
            .SelectMany(a =>
            {
                try { return a.GetTypes(); }
                catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t is not null)!; }
            })
            .Where(t => t is not null
                && typeof(IDbImageProviderModule).IsAssignableFrom(t)
                && t is { IsAbstract: false, IsInterface: false });

        foreach (var moduleType in moduleTypes)
        {
            var module = (IDbImageProviderModule)Activator.CreateInstance(moduleType)!;
            module.Register(services);
        }
    }

    private static void LoadProviderAssemblies(string prefix)
    {
        var ctx = DependencyContext.Default;
        if (ctx is null) return;

        foreach (var lib in ctx.RuntimeLibraries)
        {
            if (!lib.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                continue;

            TryLoad(lib.Name);
        }
    }

    private static void TryLoad(string assemblyName)
    {
        try
        {
            AssemblyLoadContext.Default.LoadFromAssemblyName(new AssemblyName(assemblyName));
        }
        catch
        {
        }
    }
}