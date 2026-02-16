using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace DbImageBuilder.Abstractions;

public interface ISchemaCreator<TContext> where TContext : DbContext
{
    Task CreateSchemaAsync(TContext db, bool recreate, CancellationToken ct = default);
}
