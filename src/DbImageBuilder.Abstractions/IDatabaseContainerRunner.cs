using DbImageBuilder.Abstractions.Options;
using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;

public interface IDatabaseContainerRunner : IProviderBound
{
    Task RunAsync(
        string containerName,
        CancellationToken ct = default);
}