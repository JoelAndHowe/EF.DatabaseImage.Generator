using Microsoft.EntityFrameworkCore;

namespace DbImageGenerator.GeneralUtilities;

public static class SqlScriptRunner
{
    public static async Task RunAsync(DbContext db, string path, CancellationToken ct = default)
    {
        var script = await File.ReadAllTextAsync(path, ct);

        var statements = script
            .Split(new[] { "--#STATEMENT" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToArray();

        foreach (var sql in statements)
        {
            await db.Database.ExecuteSqlRawAsync(sql, ct);
        }
    }
}