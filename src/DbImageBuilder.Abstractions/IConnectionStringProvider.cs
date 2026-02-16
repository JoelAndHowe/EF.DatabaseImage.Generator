using DbImageBuilder.Abstractions.Options;

namespace DbImageBuilder.Abstractions;

public interface IConnectionStringProvider
{
    string GetConnectionString(DbImageProvider provider, string containerName, DbImageOptions options);
}
