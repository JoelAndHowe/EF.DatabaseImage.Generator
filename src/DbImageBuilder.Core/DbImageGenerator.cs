using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Options;
using System.Data;

namespace DbImageBuilder.Core;

public sealed class DbImageGenerator<TContext> : IDbImageGenerator<TContext>
    where TContext : DbContext
{
    private readonly IEnumerable<IPreflightCheck> _preflights;
    private readonly ILogger<DbImageGenerator<TContext>> _logger;

    private readonly IProviderServiceResolver<IDatabaseImagePuller> _imagePullerResolver;
    private readonly IProviderServiceResolver<IDatabaseContainerRunner> _containerRunnerResolver;
    private readonly IProviderServiceResolver<IDatabaseReadinessCheck> _readinessResolver;
    private readonly IProviderServiceResolver<IConnectionStringProvider> _csResolver;
    private readonly IProviderServiceResolver<IDatabaseExporter> _schemaExporter;
    private readonly IProviderServiceResolver<IDatabaseImageBuilder> _imageBuilderResolver;

    private readonly IContextFactory<TContext> _contextFactory;
    private readonly ISchemaCreator<TContext> _schemaCreator;
    private readonly IOptions<DbImageOptions> _options;

    private readonly IEnumerable<IDataSeeder<TContext>> _seeders;

    public DbImageGenerator(
        IEnumerable<IPreflightCheck> preflights,
        IEnumerable<IDataSeeder<TContext>> seeders,
        ILogger<DbImageGenerator<TContext>> logger,
        IProviderServiceResolver<IDatabaseImagePuller> imagePullerResolver,
        IProviderServiceResolver<IDatabaseContainerRunner> containerRunnerResolver,
        IProviderServiceResolver<IDatabaseReadinessCheck> readinessResolver,
        IProviderServiceResolver<IConnectionStringProvider> csResolver,
        IProviderServiceResolver<IDatabaseExporter> schemaExporter,
        IProviderServiceResolver<IDatabaseImageBuilder> imageBuilderResolver,
        IContextFactory<TContext> contextFactory,
        ISchemaCreator<TContext> schemaCreator,
        IOptions<DbImageOptions> options)
    {
        _preflights = preflights;
        _logger = logger;

        _imagePullerResolver = imagePullerResolver;
        _containerRunnerResolver = containerRunnerResolver;
        _readinessResolver = readinessResolver;
        _csResolver = csResolver;
        _schemaExporter = schemaExporter;
        _contextFactory = contextFactory;
        _schemaCreator = schemaCreator;
        _imageBuilderResolver = imageBuilderResolver;
        _options = options;
        _seeders = seeders;
    }

    public async Task GenerateAsync(CancellationToken ct = default)
    {
        var options = _options.Value;

        if (string.IsNullOrWhiteSpace(options.OutputDirectory))
            throw new ArgumentException("OutputDirectory is required.", nameof(DbImageOptions));

        Directory.CreateDirectory(options.OutputDirectory);

        var imagePuller = _imagePullerResolver.Resolve(options.Provider);
        var containerRunner = _containerRunnerResolver.Resolve(options.Provider);
        var readiness = _readinessResolver.Resolve(options.Provider);
        var csProvider = _csResolver.Resolve(options.Provider);
        var builder = _imageBuilderResolver.Resolve(options.Provider);

        foreach (var check in _preflights)
        {
            _logger.LogInformation("Preflight: {Name}", check.Name);
            await check.CheckAsync(ct);
        }

        var containerName =
            !string.IsNullOrWhiteSpace(options.ContainerName)
                ? options.ContainerName!
                : $"nhswales-db-{options.Provider}-{Guid.NewGuid():N}";

        var cleanup = new DockerContainerCleanup(containerName);

        try
        {
            _logger.LogInformation("Pulling base image for {Provider}", options.Provider);
            await imagePuller.PullAsync(ct);

            _logger.LogInformation("Starting container {ContainerName} for {Provider}", containerName, options.Provider);
            await containerRunner.RunAsync(containerName, ct);

            _logger.LogInformation("Waiting for database readiness: {ContainerName}", containerName);
            await readiness.WaitUntilReadyAsync(containerName, ct);

            var connectionString = csProvider.GetConnectionString(options.Provider, containerName, options);

            _logger.LogInformation("Creating schema from EF model (recreate={Recreate})", options.RecreateDatabase);

            await using var db = _contextFactory.Create(connectionString);
            await _schemaCreator.CreateSchemaAsync(db, options.RecreateDatabase, ct);

            if (_seeders.Any())
            {
                _logger.LogInformation("Running {Count} seeders...", _seeders.Count());

                foreach (var seeder in _seeders.OrderBy(s => s.Order))
                {
                    await seeder.SeedAsync(db, ct);
                }
            }
            else
            {
                _logger.LogInformation("No seeders registered.");
            }

            _logger.LogInformation(
                "Schema created successfully for {Provider} in container {ContainerName}",
                options.Provider, containerName);

            if (options.ExportSchemaSql)
            {
                _logger.LogInformation("Exporting schema for {Provider}", options.Provider);

                var exporter = _schemaExporter.Resolve(options.Provider);

                await exporter.ExportAsync(
                    containerName,
                    connectionString,
                    options,
                    ct);
            }

            if(options.CreateContainer)
            {
                await builder.BuildAsync(containerName, options, ct);
            }
        }
        finally
        {
            if (!options.KeepTemporaryContainers)
            {
                _logger.LogInformation("Cleaning up container {ContainerName}", containerName);
                await cleanup.CleanupAsync(ct);
            }
            else
            {
                _logger.LogWarning(
                    "KeepTemporaryContainers=true; leaving container running: {ContainerName}",
                    containerName);
            }
        }
    }
}
