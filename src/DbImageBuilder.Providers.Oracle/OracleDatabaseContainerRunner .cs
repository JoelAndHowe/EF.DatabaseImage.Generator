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

    private async Task RemoveIfExistsAsync(string containerName, CancellationToken ct)
    {
        var (_, _, _) = await DockerCli.RunAsync($"rm -f {containerName}", ct);
    }

    public async Task RunAsync(string containerName, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(containerName))
            throw new ArgumentException("Container name is required.", nameof(containerName));

        var opt = _options.Value;

        if (opt.RecreateDatabase)
            await RemoveIfExistsAsync(containerName, ct);

        var image = string.IsNullOrWhiteSpace(opt.ImageTagOverride)
            ? "gvenzl/oracle-free:latest"
            : opt.ImageTagOverride;

        var adminPassword = opt.AdminPassword ?? opt.Password;
        var appUser = opt.AppUsername ?? opt.Username;
        var appPassword = opt.AppPassword ?? opt.Password;

        var args =
            $"run -d " +
            $"--name {containerName} " +
            $"-p {opt.Port}:1521 " +
            $"-e ORACLE_PASSWORD=\"{adminPassword}\" " +
            $"-e APP_USER=\"{appUser}\" " +
            $"-e APP_USER_PASSWORD=\"{appPassword}\" " +
            $"{image}";

        var (code, _, err) = await DockerCli.RunAsync(args, ct);
        if (code != 0)
            throw new Exception($"docker run failed for Oracle container '{containerName}':\n{err}");
    }
}