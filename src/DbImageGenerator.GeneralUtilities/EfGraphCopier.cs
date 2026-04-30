using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DbImageGenerator.GeneralUtilities;

public sealed class EfGraphCopier
{
    private readonly ILogger<EfGraphCopier> _logger;

    public EfGraphCopier(ILogger<EfGraphCopier> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Insert-only copy. Skips roots that already exist in target (by single-column PK).
    /// The caller supplies query "shaping": Where + Include(s).
    /// </summary>
    public async Task CopyIfMissingAsync<TEntity>(
        DbContext source,
        DbContext target,
        Func<IQueryable<TEntity>, IQueryable<TEntity>> shape,
        int batchSize = 200,
        int existsCheckChunkSize = 900,
        CancellationToken ct = default)
        where TEntity : class
    {
        var targetEntityType = target.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not in target EF model.");

        var pk = targetEntityType.FindPrimaryKey()
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} has no primary key.");

        if (pk.Properties.Count != 1)
            throw new NotSupportedException("This POC supports only single-column PK roots.");

        var pkName = pk.Properties[0].Name;

        IQueryable<TEntity> query = source.Set<TEntity>()
            .AsNoTrackingWithIdentityResolution()
            .AsSplitQuery();

        query = shape(query);

        var queryString = query.ToQueryString();

        var total = await query.CountAsync(ct);
        _logger.LogInformation("CopyIfMissing {Entity}: total source roots={Total}", typeof(TEntity).Name, total);

        for (int skip = 0; skip < total; skip += batchSize)
        {
            var batch = await query.Skip(skip).Take(batchSize).ToListAsync(ct);
            if (batch.Count == 0) break;

            var ids = batch
                .Select(e => GetPropertyValue(e, pkName))
                .Where(v => v != null)
                .ToList();

            var existingIds = await GetExistingIdsAsync<TEntity>(target, pkName, ids, existsCheckChunkSize, ct);
            var existingSet = new HashSet<object?>(existingIds);

            var toInsert = batch
                .Where(e => !existingSet.Contains(GetPropertyValue(e, pkName)))
                .ToList();

            _logger.LogInformation("Batch {Start}-{End}: source={S} insert={I} skip={K}",
                skip + 1, skip + batch.Count, batch.Count, toInsert.Count, batch.Count - toInsert.Count);

            if (toInsert.Count == 0)
                continue;

            target.ChangeTracker.Clear();

            foreach (var root in toInsert)
            {
                target.ChangeTracker.TrackGraph(root, node =>
                {
                    // Skip keyless (views, HasNoKey)
                    if (node.Entry.Metadata.FindPrimaryKey() == null)
                    {
                        node.Entry.State = EntityState.Detached;
                        return;
                    }

                    node.Entry.State = EntityState.Added;
                });
            }

            await target.SaveChangesAsync(ct);
        }

        _logger.LogInformation("Done.");
    }

    private static async Task<List<object?>> GetExistingIdsAsync<TEntity>(
        DbContext target,
        string pkName,
        List<object?> ids,
        int chunkSize,
        CancellationToken ct)
        where TEntity : class
    {
        var results = new List<object?>();

        for (int i = 0; i < ids.Count; i += chunkSize)
        {
            var chunk = ids.Skip(i).Take(Math.Min(chunkSize, ids.Count - i)).ToList();

            var existingChunk = await target.Set<TEntity>()
                .Where(e => chunk.Contains(EF.Property<object>(e, pkName)))
                .Select(e => EF.Property<object>(e, pkName))
                .ToListAsync(ct);

            results.AddRange(existingChunk);
        }

        return results;
    }

    private static object? GetPropertyValue(object entity, string propertyName)
    {
        var prop = entity.GetType().GetProperty(propertyName)
                   ?? throw new InvalidOperationException($"Property '{propertyName}' not found on {entity.GetType().Name}.");
        return prop.GetValue(entity);
    }
}
