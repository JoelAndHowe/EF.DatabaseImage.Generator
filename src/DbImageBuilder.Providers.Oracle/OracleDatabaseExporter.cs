using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Oracle;

public sealed class OracleDatabaseExporter : IDatabaseExporter
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    public async Task ExportAsync(
        string containerName,
        string connectionString,
        DbImageOptions options,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(options.OutputDirectory);

        if (options.ExportSchemaSql && options.ExportData)
        {
            await ExportDataPumpAsync(containerName, options, content: "ALL", localFileName: "full.oracle.dmp", ct);
            return;
        }

        if (options.ExportSchemaSql)
            await ExportDataPumpAsync(containerName, options, content: "METADATA_ONLY", localFileName: "schema.oracle.dmp", ct);

        if (options.ExportData)
            await ExportDataPumpAsync(containerName, options, content: "DATA_ONLY", localFileName: "data.oracle.dmp", ct);
    }

    private static async Task ExportDataPumpAsync(
        string containerName,
        DbImageOptions options,
        string content,
        string localFileName,
        CancellationToken ct)
    {
        var dumpFile = localFileName;

        var expdpArgs =
            $"exec {containerName} " +
            $"expdp system/{options.Password}@{options.DbName} " +
            $"schemas={options.Username} " +
            $"directory=DATA_PUMP_DIR " +
            $"dumpfile={dumpFile} " +
            $"content={content}";

        var (code, _, stderr) = await DockerCli.RunAsync(expdpArgs, ct);
        if (code != 0) throw new Exception($"expdp failed (content={content}):\n{stderr}");

        var containerPath = $"{options.OutputDirectory.TrimEnd('/')}/{dumpFile}";
        var localPath = Path.Combine(options.OutputDirectory, dumpFile);

        var (cpCode, _, cpErr) = await DockerCli.RunAsync($"cp {containerName}:{containerPath} {localPath}", ct);
        if (cpCode != 0)
            throw new Exception($"docker cp failed. Check OracleDumpPath ('{options.OutputDirectory}').\n{cpErr}");
    }
}