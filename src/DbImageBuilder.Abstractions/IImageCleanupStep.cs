using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;

public interface IImageCleanupStep
{
    Task CleanupAsync(CancellationToken ct = default);
}