using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions.Options;

public sealed class DbImageDiscoveryOptions
{
    public string ProviderAssemblyPrefix { get; set; } = "DbImageBuilder.Providers.";

    public bool LoadAssembliesFromDependencyContext { get; set; } = true;
}
