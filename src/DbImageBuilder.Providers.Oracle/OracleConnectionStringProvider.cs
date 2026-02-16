using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Options;

namespace DbImageBuilder.Providers.Oracle;


public sealed class OracleConnectionStringProvider : IConnectionStringProvider, IProviderBound
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    public string GetConnectionString(DbImageProvider provider, string containerName, DbImageOptions options)
    {
        return $"User Id={options.Username};Password={options.Password};Data Source={options.Host}:{options.Port}/{options.DbName};Pooling=false";
    }
}