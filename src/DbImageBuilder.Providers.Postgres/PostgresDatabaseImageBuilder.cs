using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Postgres;


public sealed class PostgresDatabaseImageBuilder : IDatabaseImageBuilder
{
    public DbImageProvider Provider => DbImageProvider.Postgres;

    public async Task BuildAsync(string containerName, DbImageOptions options, CancellationToken ct = default)
    {
        Directory.CreateDirectory(options.OutputDirectory);

        var baseImage = string.IsNullOrWhiteSpace(options.ImageTagOverride)
            ? "postgres:16"
            : options.ImageTagOverride!;

        var dockerfilePath = Path.Combine(options.OutputDirectory, "Dockerfile");

        var lines = new List<string>
        {
            $"FROM {baseImage}",
            "",
            "# Scripts in this directory run on first start when PGDATA is empty.",
        };

        var schemaPath = Path.Combine(options.OutputDirectory, "schema.postgres.sql");
        if (options.ExportSchemaSql && File.Exists(schemaPath))
            lines.Add("COPY schema.postgres.sql /docker-entrypoint-initdb.d/001_schema.sql");

        var dataPath = Path.Combine(options.OutputDirectory, "data.postgres.sql");
        if (options.ExportData && File.Exists(dataPath))
            lines.Add("COPY data.postgres.sql /docker-entrypoint-initdb.d/002_data.sql");

        lines.Add("");
        lines.Add("ENV POSTGRES_DB=appdb");

        await File.WriteAllLinesAsync(dockerfilePath, lines, ct);

        var imageName = options.FinalImageName;

        var args = $"build -t {imageName} -f \"{dockerfilePath}\" \"{options.OutputDirectory}\"";
        var (code, _, err) = await DockerCli.RunAsync(args, ct);
        if (code != 0)
            throw new Exception($"docker build failed for {imageName}:\n{err}");
    }
}