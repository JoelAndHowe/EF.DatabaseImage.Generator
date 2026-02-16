using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Oracle;

public sealed class OracleReadinessCheck : IDatabaseReadinessCheck
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    private readonly ILogger<OracleReadinessCheck> _logger;
    private readonly IOptions<DbImageOptions> _options;

    public OracleReadinessCheck(ILogger<OracleReadinessCheck> logger, IOptions<DbImageOptions> options)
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

            var (code, stdout, _) = await DockerCli.RunAsync($"logs {containerName} --tail 250", ct);
            if (code == 0 && LooksReady(stdout))
            {
                _logger.LogInformation("Oracle ready: {Container}", containerName);
                return;
            }

            await Task.Delay(opt.ReadinessPollInterval, ct);
        }

        throw new TimeoutException($"Oracle in '{containerName}' not ready within {opt.ReadinessTimeout}.");
    }

    private static bool LooksReady(string logs)
        => logs.Contains("DATABASE IS READY TO USE", StringComparison.OrdinalIgnoreCase)
        || logs.Contains("DATABASE IS READY", StringComparison.OrdinalIgnoreCase);
}