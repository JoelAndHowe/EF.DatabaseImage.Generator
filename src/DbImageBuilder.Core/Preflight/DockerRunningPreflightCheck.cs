using Microsoft.Extensions.Logging;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Exceptions;
using System.ComponentModel;
using System.Diagnostics;

namespace DbImageBuilder.Core.Preflight;
public sealed class DockerRunningPreflightCheck : IPreflightCheck
{
    private readonly ILogger<DockerRunningPreflightCheck> _logger;

    public DockerRunningPreflightCheck(ILogger<DockerRunningPreflightCheck> logger)
        => _logger = logger;

    public string Name => "Docker daemon available";

    public async Task CheckAsync(CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = "info",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var p = Process.Start(psi);
            if (p is null)
                throw new PreflightException("Failed to start docker process.");

            var stdoutTask = p.StandardOutput.ReadToEndAsync();
            var stderrTask = p.StandardError.ReadToEndAsync();

            await p.WaitForExitAsync(ct);

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            if (p.ExitCode != 0)
            {
                _logger.LogError("docker info failed. stderr: {Err}", stderr);
                throw new PreflightException(
                    "Docker doesn't appear to be running (docker info failed). Start Docker Desktop / dockerd and try again.");
            }

            // Optional: log a tiny hint it's working
            _logger.LogInformation("Docker OK.");
        }
        catch (Win32Exception ex)
        {
            // docker not found on PATH
            throw new PreflightException(
                "Docker CLI not found. Install Docker Desktop or ensure `docker` is on PATH.", ex);
        }
    }
}