using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Docker.Utility;
using global::DbImageBuilder.Abstractions;

using Microsoft.Extensions.Options;

namespace DbImageBuilder.Providers.Postgres;

public sealed class PostgresDatabaseExporter : IDatabaseExporter
{
    public DbImageProvider Provider => DbImageProvider.Postgres;

    public async Task ExportAsync(
        string containerName,
        string connectionString,
        DbImageOptions options,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(options.OutputDirectory);

        if (options.ExportSchemaSql)
        {
            var schemaFile = Path.Combine(options.OutputDirectory, "schema.postgres.sql");

            var args =
                $"exec {containerName} " +
                $"pg_dump -U {options.Username} -d {options.DbName} " +
                $"--schema-only";

            var (code, stdout, stderr) = await DockerCli.RunAsync(args, ct);
            if (code != 0) throw new Exception($"pg_dump --schema-only failed:\n{stderr}");

            await File.WriteAllTextAsync(schemaFile, stdout, ct);
        }

        if (options.ExportData)
        {
            var dataFile = Path.Combine(options.OutputDirectory, "data.postgres.sql");

            // --data-only exports rows. --column-inserts is more portable (safer with column order),
            // but makes larger scripts. You can remove it if you prefer COPY-based dumps.
            var args =
                $"exec {containerName} " +
                $"pg_dump -U {options.Username} -d {options.DbName} " +
                $"--data-only --column-inserts";

            var (code, stdout, stderr) = await DockerCli.RunAsync(args, ct);
            if (code != 0) throw new Exception($"pg_dump --data-only failed:\n{stderr}");

            await File.WriteAllTextAsync(dataFile, stdout, ct);
        }
    }
}
