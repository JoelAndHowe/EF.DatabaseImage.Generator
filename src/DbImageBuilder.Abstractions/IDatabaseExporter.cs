using DbImageBuilder.Abstractions.Options;
using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;
public interface IDatabaseExporter : IProviderBound
{
    Task ExportAsync(
        string containerName,
        string connectionString,
        DbImageOptions options,
        CancellationToken ct = default);
}
