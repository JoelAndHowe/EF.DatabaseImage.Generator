using System.Diagnostics;

namespace DbImageBuilder.Docker.Utility;

public static class DockerCli
{
    public static async Task<(int ExitCode, string StdOut, string StdErr)> RunAsync(
        string arguments,
        CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "docker",
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var p = Process.Start(psi);
        if (p is null)
            throw new InvalidOperationException("Failed to start docker process.");

        var stdoutTask = p.StandardOutput.ReadToEndAsync();
        var stderrTask = p.StandardError.ReadToEndAsync();

        await p.WaitForExitAsync(ct).ConfigureAwait(false);

        return (p.ExitCode, await stdoutTask, await stderrTask);
    }
}
