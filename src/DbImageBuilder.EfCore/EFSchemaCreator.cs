using Microsoft.EntityFrameworkCore;
using DbImageBuilder.Abstractions;

namespace DbImageBuilder.EfCore;

public sealed class EfSchemaCreator<TContext> : ISchemaCreator<TContext>
    where TContext : DbContext
{
    public async Task CreateSchemaAsync(TContext db, bool recreate, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (recreate)
            await db.Database.EnsureDeletedAsync(ct).ConfigureAwait(false);

        await db.Database.EnsureCreatedAsync(ct).ConfigureAwait(false);
    }
}
