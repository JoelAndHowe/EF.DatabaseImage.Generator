using DbImageBuilder.Abstractions.Options;
using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;
public interface IDatabaseImagePuller : IProviderBound
{
    Task PullAsync(CancellationToken ct = default);
}