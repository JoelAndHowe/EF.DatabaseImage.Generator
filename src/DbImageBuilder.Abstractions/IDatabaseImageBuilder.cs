using DbImageBuilder.Abstractions.Options;
using System.Threading.Tasks;
using System.Threading;

namespace DbImageBuilder.Abstractions;

public interface IDatabaseImageBuilder : IProviderBound
{
    Task BuildAsync(
        string containerName,
        DbImageOptions options,
        CancellationToken ct = default);
}