using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using Microsoft.Extensions.Options;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Postgres;

public sealed class PostgresImagePuller : IDatabaseImagePuller
{
    public DbImageProvider Provider => DbImageProvider.Postgres;

    private readonly IOptions<DbImageOptions> _options;

    public PostgresImagePuller(IOptions<DbImageOptions> options)
        => _options = options;

    public async Task PullAsync(CancellationToken ct = default)
    {
        var opt = _options.Value;

        var image = string.IsNullOrWhiteSpace(opt.ImageTagOverride)
            ? "postgres:16"
            : opt.ImageTagOverride!;

        var (code, _, err) = await DockerCli.RunAsync($"pull {image}", ct);

        if (code != 0)
            throw new Exception($"docker pull failed for {image}:\n{err}");
    }
}
