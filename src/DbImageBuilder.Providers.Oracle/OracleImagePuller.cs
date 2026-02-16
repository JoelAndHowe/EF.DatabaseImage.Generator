using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Oracle;


public sealed class OracleImagePuller : IDatabaseImagePuller
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    private readonly IOptions<DbImageOptions> _options;

    public OracleImagePuller(IOptions<DbImageOptions> options)
        => _options = options;

    public async Task PullAsync(CancellationToken ct = default)
    {
        var opt = _options.Value;

        var image = string.IsNullOrWhiteSpace(opt.ImageTagOverride)
            ? "gvenzl/oracle-free:latest"
            : opt.ImageTagOverride!;

        var (code, _, err) = await DockerCli.RunAsync($"pull {image}", ct);

        if (code != 0)
            throw new Exception($"docker pull failed for {image}:\n{err}");
    }
}