using System;

namespace DbImageBuilder.Abstractions.Options;

/// <summary>
/// Options instance used to configure the database image generation pipeline.
/// Bound from configuration (e.g. appsettings.json).
/// </summary>
public sealed record DbImageOptions
{
    /// <summary>
    /// The technology provider for the database (e.g., Oracle, Postgres).
    /// </summary>
    public DbImageProvider Provider { get; init; }

    /// <summary>
    /// Where we want to output the build scripts / artifacts.
    /// </summary>
    public string OutputDirectory { get; init; } = "out";

    /// <summary>
    /// Optional override for the base image tag (e.g. postgres:15).
    /// </summary>
    public string? ImageTagOverride { get; init; }

    /// <summary>
    /// Optional container name. If not provided, one will be generated.
    /// </summary>
    public string? ContainerName { get; init; }

    /// <summary>
    /// If true, drop and recreate the database/schema.
    /// </summary>
    public bool RecreateDatabase { get; init; } = true;

    /// <summary>
    /// Export schema SQL scripts.
    /// </summary>
    public bool ExportSchemaSql { get; init; } = true;

    /// <summary>
    /// Export data.
    /// </summary>
    public bool ExportData { get; init; } = true;

    /// <summary>
    /// Creates the DB docker container
    /// </summary>
    public bool CreateContainer { get; init; } = true;

    /// <summary>
    /// Keep temporary containers for debugging.
    /// </summary>
    public bool KeepTemporaryContainers { get; init; } = false;

    /// <summary>
    /// Optional subset of tables to export.
    /// </summary>
    public string[]? Tables { get; init; }

    // ------------------------------------------------------------------
    // Connection settings (shared shape for provider abstraction)
    // ------------------------------------------------------------------

    /// <summary>
    /// Hostname for the database container.
    /// </summary>
    public string Host { get; init; } = "localhost";

    /// <summary>
    /// External port mapped to the container database port.
    /// </summary>
    public int Port { get; init; }

    /// <summary>
    /// Database username.
    /// </summary>
    public string Username { get; init; } = string.Empty;

    /// <summary>
    /// Database password.
    /// </summary>
    public string Password { get; init; } = string.Empty;

    /// <summary>
    /// Database/service name.
    /// Postgres → database name
    /// Oracle → service name / PDB
    /// </summary>
    public string DbName { get; init; } = string.Empty;

    // ------------------------------------------------------------------
    // Readiness / startup polling
    // ------------------------------------------------------------------

    /// <summary>
    /// Maximum time to wait for DB readiness.
    /// </summary>
    public TimeSpan ReadinessTimeout { get; init; } = TimeSpan.FromMinutes(3);

    /// <summary>
    /// Poll interval for readiness checks.
    /// </summary>
    public TimeSpan ReadinessPollInterval { get; init; } = TimeSpan.FromSeconds(2);

    public string FinalImageName { get; init; } = "nhswales/db:seeded";

    // Oracle specific

    public string? AdminPassword { get; set; }

    public string? AppUsername { get; set; }
    public string? AppPassword { get; set; }

    public string? ServiceName { get; set; }
    public string[] AdditionalSchemas { get; set; } = [];
}
