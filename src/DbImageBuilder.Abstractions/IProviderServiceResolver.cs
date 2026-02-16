using DbImageBuilder.Abstractions.Options;

namespace DbImageBuilder.Abstractions;

public interface IProviderServiceResolver<TService>
{
    TService Resolve(DbImageProvider provider);
}