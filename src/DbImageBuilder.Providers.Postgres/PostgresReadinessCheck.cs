using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Postgres;

public sealed class PostgresReadinessCheck : IDatabaseReadinessCheck
{
    public DbImageProvider Provider => DbImageProvider.Postgres;

    private readonly ILogger<PostgresReadinessCheck> _logger;
    private readonly IOptions<DbImageOptions> _options;

    public PostgresReadinessCheck(ILogger<PostgresReadinessCheck> logger, IOptions<DbImageOptions> options)
    {
        _logger = logger;
        _options = options;
    }

    public async Task WaitUntilReadyAsync(string containerName, CancellationToken ct = default)
    {
        var opt = _options.Value;

        var deadline = DateTimeOffset.UtcNow + opt.ReadinessTimeout;

        while (DateTimeOffset.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();

            var (code, _, _) = await DockerCli.RunAsync($"exec {containerName} pg_isready", ct);
            if (code == 0)
            {
                _logger.LogInformation("Postgres ready: {Container}", containerName);
                return;
            }

            await Task.Delay(opt.ReadinessPollInterval, ct);
        }

        throw new TimeoutException($"Postgres in '{containerName}' not ready within {opt.ReadinessTimeout}.");
    }
}
