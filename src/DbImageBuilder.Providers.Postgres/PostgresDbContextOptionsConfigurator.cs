using Microsoft.EntityFrameworkCore;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;

namespace DbImageBuilder.Providers.Postgres;

public sealed class PostgresDbContextOptionsConfigurator : IDbContextOptionsConfigurator
{
    public DbImageProvider Provider => DbImageProvider.Postgres;

    public void Configure(DbContextOptionsBuilder builder, string connectionString, DbImageOptions options)
        => builder.UseNpgsql(connectionString);
}
