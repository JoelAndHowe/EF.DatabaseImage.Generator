using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Core;
using DbImageBuilder.Providers.Oracle;
using DbImageBuilder.Providers.Postgres;
using DbImageBuilder.Tooling.Cli;
using DbImageBuilder.Tooling.Cli.Seeders;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((ctx, cfg) =>
    {
        cfg.AddJsonFile("appsettings.json", optional: false);
        cfg.AddEnvironmentVariables();
    })
    .ConfigureServices((ctx, services) =>
    {
        services.Configure<DbImageOptions>(
            ctx.Configuration.GetSection("DbImage"));
        services.AddLogging(b => b.AddConsole());

        services.AddSingleton(typeof(IProviderServiceResolver<>), typeof(ProviderServiceResolver<>));
        services.AddSingleton(typeof(IContextFactory<>), typeof(DiContextFactory<>));

        services.AddDbImagePostgresProvider();
        services.AddDbImageOracleProvider();

        services.AddSingleton<IDataSeeder<ExampleDbContext>, UsersSeeder>();

        services.AddDbImageGenerator<ExampleDbContext>(ctx.Configuration);
    })
    .Build();

var generator = host.Services.GetRequiredService<IDbImageGenerator<ExampleDbContext>>();

await generator.GenerateAsync();