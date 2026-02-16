using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Options;

namespace DbImageBuilder.Providers.Postgres;

public sealed class PostgresConnectionStringProvider : IConnectionStringProvider, IProviderBound
{
    public DbImageProvider Provider => DbImageProvider.Postgres;

    public string GetConnectionString(DbImageProvider provider, string containerName, DbImageOptions options)
    {
        return $"Host={options.Host};Port={options.Port};Database={options.DbName};Username={options.Username};Password={options.Password};Pooling=false";
    }
}