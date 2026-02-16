using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;

public interface IDataSeeder<TContext>
    where TContext : DbContext
{
    int Order => 0;
    Task SeedAsync(TContext db, CancellationToken ct = default);
}
