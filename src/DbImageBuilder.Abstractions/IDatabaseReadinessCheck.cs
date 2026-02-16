using DbImageBuilder.Abstractions.Options;
using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;
public interface IDatabaseReadinessCheck : IProviderBound
{
    Task WaitUntilReadyAsync(string containerName, CancellationToken ct = default);
}