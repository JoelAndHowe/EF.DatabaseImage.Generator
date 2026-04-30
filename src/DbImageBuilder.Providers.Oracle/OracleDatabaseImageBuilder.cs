using System.Text;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Options;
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

        var content = (options.ExportSchemaSql, options.ExportData) switch
        {
            (true, true) => "ALL",
            (true, false) => "METADATA_ONLY",
            (false, true) => "DATA_ONLY",
            _ => "ALL"
        };

        var service = string.IsNullOrWhiteSpace(options.ServiceName)
            ? (string.IsNullOrWhiteSpace(options.DbName) ? "FREEPDB1" : options.DbName)
            : options.ServiceName;

        var primarySchema = options.AppUsername ?? options.Username;
        var additionalSchemas = options.AdditionalSchemas ?? Array.Empty<string>();

        var disallowedSchemas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SYS",
            "SYSTEM"
        };

        var allSchemas = additionalSchemas
            .Concat(string.IsNullOrWhiteSpace(primarySchema)
                ? Enumerable.Empty<string>()
                : new[] { primarySchema })
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToUpperInvariant())
            .Where(s => !disallowedSchemas.Contains(s))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (allSchemas.Count == 0)
            throw new Exception("No schemas found to import.");

        var schemaList = string.Join(",", allSchemas);

        var importShPath = Path.Combine(options.OutputDirectory, "010_import.sh");
        var dockerfilePath = Path.Combine(options.OutputDirectory, "Dockerfile");

        var importScript = $$"""
#!/bin/bash
set -euo pipefail

DUMP_FILE="{{dumpFile}}"
SOURCE_DUMP="/tmp/${DUMP_FILE}"
SERVICE="{{service}}"
CONTENT="{{content}}"
SCHEMA_LIST="{{schemaList}}"
IMPORT_LOG="${DUMP_FILE}.import.log"

echo "Importing Data Pump dump: ${DUMP_FILE}"
echo "Schemas to ensure exist: ${SCHEMA_LIST}"

if [ ! -f "${SOURCE_DUMP}" ]; then
  echo "Source dump file not found: ${SOURCE_DUMP}"
  ls -l /tmp || true
  exit 1
fi

if [ -z "${ORACLE_PASSWORD:-}" ]; then
  echo "ORACLE_PASSWORD is not set."
  exit 1
fi

if [ -z "${APP_USER_PASSWORD:-}" ]; then
  echo "APP_USER_PASSWORD is not set."
  exit 1
fi

DP_DIR_PATH=$(
sqlplus -s "system/${ORACLE_PASSWORD}@//localhost:1521/${SERVICE}" <<'SQL'
set heading off
set feedback off
set pagesize 0
set trimspool on
set linesize 32767
whenever sqlerror exit 1
select directory_path from dba_directories where directory_name='DATA_PUMP_DIR';
exit
SQL
)

DP_DIR_PATH="$(echo "$DP_DIR_PATH" | tr -d '\r' | tail -n 1 | xargs)"

if [ -z "$DP_DIR_PATH" ]; then
  echo "Failed to resolve DATA_PUMP_DIR filesystem path"
  exit 1
fi

echo "DATA_PUMP_DIR path: ${DP_DIR_PATH}"
echo "Copying dump into DATA_PUMP_DIR..."
cp -f "${SOURCE_DUMP}" "${DP_DIR_PATH}/${DUMP_FILE}"

echo "Ensuring schema users exist before import..."

for SCHEMA in $(echo "$SCHEMA_LIST" | tr ',' ' '); do
  EXISTS=$(
  sqlplus -s "system/${ORACLE_PASSWORD}@//localhost:1521/${SERVICE}" <<SQL
set heading off
set feedback off
set pagesize 0
set trimspool on
set linesize 32767
whenever sqlerror exit 1
select count(*) from dba_users where username = upper('${SCHEMA}');
exit
SQL
  )

  EXISTS="$(echo "$EXISTS" | tr -d '\r' | tail -n 1 | xargs)"

  if [ "$EXISTS" = "0" ]; then
    echo "Creating missing schema user: ${SCHEMA}"

    sqlplus -s "system/${ORACLE_PASSWORD}@//localhost:1521/${SERVICE}" <<SQL
whenever sqlerror exit 1
create user ${SCHEMA} identified by "${APP_USER_PASSWORD}";
grant connect, resource to ${SCHEMA};
alter user ${SCHEMA} quota unlimited on users;
exit
SQL
  else
    echo "Schema user ${SCHEMA} already exists."
  fi
done

echo "Starting Data Pump import..."
set +e
impdp "system/${ORACLE_PASSWORD}@//localhost:1521/${SERVICE}" \
  directory=DATA_PUMP_DIR \
  dumpfile=${DUMP_FILE} \
  logfile=${IMPORT_LOG} \
  content=${CONTENT} \
  exclude=USER
IMPDP_EXIT=$?
set -e

LOG_PATH="${DP_DIR_PATH}/${IMPORT_LOG}"

if [ $IMPDP_EXIT -ne 0 ]; then
  echo "impdp exited with code ${IMPDP_EXIT}"

  if [ -f "${LOG_PATH}" ]; then
    echo "----- Data Pump log -----"
    cat "${LOG_PATH}"
    echo "-------------------------"
  else
    echo "Import log not found at ${LOG_PATH}"
  fi

  exit $IMPDP_EXIT
fi

echo "Import complete."
""";

        importScript = importScript.Replace("\r\n", "\n");
        await File.WriteAllTextAsync(importShPath, importScript, new UTF8Encoding(false), ct);

        var dockerfile = new List<string>
        {
            $"FROM {baseImage}",
            "",
            $"COPY --chmod=0644 {dumpFile} /tmp/{dumpFile}",
            "COPY --chmod=0755 010_import.sh /container-entrypoint-initdb.d/010_import.sh",
        };

        await File.WriteAllLinesAsync(dockerfilePath, dockerfile, ct);

        var imageName = options.FinalImageName;
        var args = $"build -t {imageName} -f \"{dockerfilePath}\" \"{options.OutputDirectory}\"";
        var (code, _, err) = await DockerCli.RunAsync(args, ct);

        if (code != 0)
            throw new Exception($"docker build failed for {imageName}:\n{err}");
    }
}