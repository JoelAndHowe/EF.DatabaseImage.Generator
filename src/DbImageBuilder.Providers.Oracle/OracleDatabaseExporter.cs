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

    private static async Task<List<string>> GetExportSchemasAsync(
    string containerName,
    string adminPassword,
    string serviceName,
    CancellationToken ct)
    {
        var sql =
            "set heading off\n" +
            "set feedback off\n" +
            "set pagesize 0\n" +
            "set trimspool on\n" +
            "set linesize 32767\n" +
            "select username\n" +
            "from dba_users\n" +
            "where oracle_maintained = 'N'\n" +
            "  and common = 'NO'\n" +
            "order by username;\n" +
            "exit\n";

        var cmd =
            $"exec {containerName} bash -lc " +
            $"\"echo -e \\\"{sql.Replace("\\", "\\\\").Replace("\"", "\\\"")}\\\" " +
            $"| sqlplus -s system/{EscapeBash(adminPassword)}@//localhost:1521/{serviceName}\"";

        var (code, stdout, stderr) = await DockerCli.RunAsync(cmd, ct);
        if (code != 0)
            throw new Exception($"Failed to query export schemas:\n{stderr}\n{stdout}");

        var schemas = stdout
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .Where(l =>
                !string.IsNullOrWhiteSpace(l) &&
                !l.StartsWith("SP2-", StringComparison.OrdinalIgnoreCase) &&
                !l.StartsWith("ORA-", StringComparison.OrdinalIgnoreCase))
            .ToList();

        return schemas;
    }

    private static async Task ExportDataPumpAsync(
    string containerName,
    DbImageOptions options,
    string content,
    string localFileName,
    CancellationToken ct)
    {
        Directory.CreateDirectory(options.OutputDirectory);

        var adminPassword = options.AdminPassword ?? options.Password;
        var service = options.ServiceName ?? options.DbName ?? "FREEPDB1";
        var dbSchemas = await GetExportSchemasAsync(containerName, adminPassword, service, ct);

        var additional = options.AdditionalSchemas ?? Array.Empty<string>();

        var primarySchema = options.AppUsername ?? options.Username;

        var allSchemas = dbSchemas
            .Concat(additional)
            .Concat(string.IsNullOrWhiteSpace(primarySchema) ? [] : [primarySchema])
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        if (!allSchemas.Any())
            throw new Exception("No schemas found to export.");

        var schemaList = string.Join(",", allSchemas);


        var dumpFile = localFileName;
        var logFile = Path.ChangeExtension(localFileName, ".log");

        var expdpCmd =
            $"exec {containerName} bash -lc " +
            $"\"expdp userid=system/{EscapeBash(adminPassword)}@//localhost:1521/{service} " +
            $"schemas={schemaList} directory=DATA_PUMP_DIR dumpfile={dumpFile} logfile={logFile} content={content}\"";

        var (code, stdout, stderr) = await DockerCli.RunAsync(expdpCmd, ct);
        if (code != 0)
            throw new Exception($"expdp failed (content={content}):\n{stderr}\n{stdout}");

        var dataPumpPath = await GetDataPumpDirPathAsync(containerName, adminPassword, service, ct);
        dataPumpPath = dataPumpPath.Trim().Replace("\r", "").Replace("\n", "");

        if (string.IsNullOrWhiteSpace(dataPumpPath))
            throw new Exception("Resolved DATA_PUMP_DIR path is empty.");

        var localDumpPath = Path.Combine(options.OutputDirectory, dumpFile);
        var localLogPath = Path.Combine(options.OutputDirectory, logFile);

        var containerDumpPath = $"{containerName}:{dataPumpPath.TrimEnd('/')}/{dumpFile}";
        var containerLogPath = $"{containerName}:{dataPumpPath.TrimEnd('/')}/{logFile}";

        var (cpDumpCode, _, cpDumpErr) = await DockerCli.RunAsync($"cp \"{containerDumpPath}\" \"{localDumpPath}\"", ct);
        if (cpDumpCode != 0) throw new Exception($"docker cp failed for dump:\n{cpDumpErr}");

        var (cpLogCode, _, cpLogErr) = await DockerCli.RunAsync($"cp \"{containerLogPath}\" \"{localLogPath}\"", ct);
        if (cpLogCode != 0) throw new Exception($"docker cp failed for log:\n{cpLogErr}");
    }

    private static async Task<string> GetDataPumpDirPathAsync(
        string containerName,
        string adminPassword,
        string serviceName,
        CancellationToken ct)
    {
        var sql =
            "set heading off\n" +
            "set feedback off\n" +
            "set pagesize 0\n" +
            "set trimspool on\n" +
            "set linesize 32767\n" +
            "select directory_path from dba_directories where directory_name='DATA_PUMP_DIR';\n" +
            "exit\n";

        var cmd =
            $"exec {containerName} bash -lc " +
            $"\"echo -e \\\"{sql.Replace("\\", "\\\\").Replace("\"", "\\\"")}\\\" " +
            $"| sqlplus -s system/{EscapeBash(adminPassword)}@//localhost:1521/{serviceName}\"";

        var (code, stdout, stderr) = await DockerCli.RunAsync(cmd, ct);
        if (code != 0)
            throw new Exception($"Failed to query DATA_PUMP_DIR path:\n{stderr}\n{stdout}");

        var path = stdout
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.Trim())
            .FirstOrDefault(l => !string.IsNullOrWhiteSpace(l) &&
                                 !l.StartsWith("SP2-", StringComparison.OrdinalIgnoreCase) &&
                                 !l.StartsWith("ORA-", StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(path))
            throw new Exception($"DATA_PUMP_DIR path query did not return a path.\nSTDOUT:\n{stdout}\nSTDERR:\n{stderr}");

        return path;
    }

    private static string EscapeBash(string s) =>
        s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("$", "\\$").Replace("!", "\\!");
}