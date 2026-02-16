using Microsoft.EntityFrameworkCore;
using DbImageBuilder.Abstractions.Options;
using DbImageBuilder.Abstractions;

namespace DbImageBuilder.Providers.Oracle;


public sealed class OracleDbContextOptionsConfigurator : IDbContextOptionsConfigurator
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    public void Configure(DbContextOptionsBuilder builder, string connectionString, DbImageOptions options)
        => builder.UseOracle(connectionString);
}