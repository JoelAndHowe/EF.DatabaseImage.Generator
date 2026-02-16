using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Oracle;

public sealed class OracleDatabaseContainerRunner : IDatabaseContainerRunner
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    private readonly IOptions<DbImageOptions> _options;

    public OracleDatabaseContainerRunner(IOptions<DbImageOptions> options)
        => _options = options;

    public async Task RunAsync(string containerName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(containerName))
            throw new ArgumentException("Container name is required.", nameof(containerName));

        var opt = _options.Value;

        var image = string.IsNullOrWhiteSpace(opt.ImageTagOverride)
            ? "gvenzl/oracle-free:latest"
            : opt.ImageTagOverride;

        // NOTE: internal container port is 1521; opt.Port is host port
        // gvenzl/oracle-free uses ORACLE_PASSWORD for SYSTEM password
        var args =
            $"run -d --name {containerName} " +
            $"-e ORACLE_PASSWORD={opt.Password} " +
            $"-p {opt.Port}:1521 " +
            $"{image}";

        var (code, _, err) = await DockerCli.RunAsync(args, ct);
        if (code != 0)
            throw new Exception($"docker run failed for Oracle container '{containerName}':\n{err}");
    }
}