using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Postgres;
public sealed class PostgresDatabaseContainerRunner : IDatabaseContainerRunner
{
    public DbImageProvider Provider => DbImageProvider.Postgres;

    private readonly IOptions<DbImageOptions> _options;

    public PostgresDatabaseContainerRunner(IOptions<DbImageOptions> options)
        => _options = options;

    public async Task RunAsync(string containerName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(containerName))
            throw new ArgumentException("Container name is required.", nameof(containerName));

        var opt = _options.Value;

        var image = string.IsNullOrWhiteSpace(opt.ImageTagOverride)
            ? "postgres:16"
            : opt.ImageTagOverride;

        // NOTE: internal container port is 5432; opt.Port is host port
        var args =
            $"run -d --name {containerName} " +
            $"-e POSTGRES_PASSWORD={opt.Password} " +
            $"-e POSTGRES_USER={opt.Username} " +
            $"-e POSTGRES_DB={opt.DbName} " +
            $"-p {opt.Port}:5432 " +
            $"{image}";

        var (code, _, err) = await DockerCli.RunAsync(args, ct);
        if (code != 0)
            throw new Exception($"docker run failed for Postgres container '{containerName}':\n{err}");
    }
}