using DbImageBuilder.Abstractions;
using System.Diagnostics;

namespace DbImageBuilder.Core;

public sealed class DockerContainerCleanup : IImageCleanupStep
{
    private readonly string _containerName;

    public DockerContainerCleanup(string containerName)
        => _containerName = containerName;

    public async Task CleanupAsync(CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = $"rm -f {_containerName}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var p = Process.Start(psi);
        if (p is null) return;

        await p.WaitForExitAsync(ct);
    }
}