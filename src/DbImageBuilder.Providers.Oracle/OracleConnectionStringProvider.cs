using DbImageBuilder.Abstractions;
using DbImageBuilder.Abstractions.Options;

namespace DbImageBuilder.Providers.Oracle;

public sealed class OracleConnectionStringProvider : IConnectionStringProvider, IProviderBound
{
    public DbImageProvider Provider => DbImageProvider.Oracle;

    public string GetConnectionString(DbImageProvider provider, string containerName, DbImageOptions options)
    {
        var user = options.AppUsername ?? options.Username;
        var password = options.AppPassword ?? options.Password;
        var service = options.ServiceName ?? options.DbName ?? "FREEPDB1";

        return $"User Id={user};Password={password};Data Source={options.Host}:{options.Port}/{service};Pooling=false";
    }
}