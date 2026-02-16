using DbImageBuilder.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace DbImageBuilder.Tooling.Cli.Seeders;

public sealed class UsersSeeder : IDataSeeder<ExampleDbContext>
{
    int Order => 1;
    public async Task SeedAsync(ExampleDbContext db, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct))
            return;

        db.Users.AddRange(
            new User { Email = "alice@example.com", DisplayName = "Alice" },
            new User { Email = "bob@example.com", DisplayName = "Bob" }
        );

        await db.SaveChangesAsync(ct);
    }
}
