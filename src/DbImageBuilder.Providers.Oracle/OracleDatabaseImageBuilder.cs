using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Docker.Utility;

namespace DbImageBuilder.Providers.Oracle;

public sealed class OracleDatabaseImageBuilder : IDatabaseImageBuilder
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    public async Task BuildAsync(string containerName, DbImageOptions options, CancellationToken ct = default)
    {
        Directory.CreateDirectory(options.OutputDirectory);

        var baseImage = string.IsNullOrWhiteSpace(options.ImageTagOverride)
            ? "gvenzl/oracle-free:latest"
            : options.ImageTagOverride!;

        // Choose dump artifact name based on flags
        var dumpFile = (options.ExportSchemaSql, options.ExportData) switch
        {
            (true, true) => "full.oracle.dmp",
            (true, false) => "schema.oracle.dmp",
            (false, true) => "data.oracle.dmp",
            _ => throw new InvalidOperationException("Nothing to build (no schema/data selected).")
        };

        var localDumpPath = Path.Combine(options.OutputDirectory, dumpFile);
        if (!File.Exists(localDumpPath))
            throw new FileNotFoundException($"Expected Oracle dump file not found: {localDumpPath}");

        // NOTE: For gvenzl/oracle-* images, init scripts can be placed in /container-entrypoint-initdb.d
        // and DATA_PUMP_DIR exists. We'll copy dump to /opt/oracle/dpdump/ (commonly used).
        var importShPath = Path.Combine(options.OutputDirectory, "010_import.sh");
        var dockerfilePath = Path.Combine(options.OutputDirectory, "Dockerfile");

        var importScript = $$"""
#!/bin/bash
set -e

echo "Importing Data Pump dump: {{dumpFile}}"

# Uses FREEPDB1 by default in gvenzl/oracle-free.
# Assumes ORACLE_PASSWORD is set for SYSTEM by the base image.
impdp system/"$ORACLE_PASSWORD"@FREEPDB1 \
  directory=DATA_PUMP_DIR \
  dumpfile={{dumpFile}} \
  content={{(options.ExportSchemaSql && options.ExportData ? "ALL" : options.ExportSchemaSql ? "METADATA_ONLY" : "DATA_ONLY")}} \
  schemas={{options.Username}}

echo "Import complete."
""";

        await File.WriteAllTextAsync(importShPath, importScript, ct);

        // Ensure LF + executable bit isn’t perfect on Windows, but the image is Linux:
        // You can add a chmod in Dockerfile.
        var dockerfile = new List<string>
        {
            $"FROM {baseImage}",
            "",
            // Copy dump into a location reachable by DATA_PUMP_DIR (varies by image; gvenzl works with DATA_PUMP_DIR)
            $"COPY {dumpFile} /opt/oracle/dpdump/{dumpFile}",
            "COPY 010_import.sh /container-entrypoint-initdb.d/010_import.sh",
            "",
            "RUN chmod +x /container-entrypoint-initdb.d/010_import.sh",
        };

        await File.WriteAllLinesAsync(dockerfilePath, dockerfile, ct);

        var imageName = options.FinalImageName;

        var args = $"build -t {imageName} -f \"{dockerfilePath}\" \"{options.OutputDirectory}\"";
        var (code, _, err) = await DockerCli.RunAsync(args, ct);
        if (code != 0)
            throw new Exception($"docker build failed for {imageName}:\n{err}");
    }
}