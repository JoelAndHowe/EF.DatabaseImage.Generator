using Microsoft.EntityFrameworkCore;
using DbImageBuilder.Abstractions.Options;

namespace DbImageBuilder.Abstractions;

public interface IDbContextOptionsConfigurator : IProviderBound
{
    void Configure(DbContextOptionsBuilder builder, string connectionString, DbImageOptions options);
}
