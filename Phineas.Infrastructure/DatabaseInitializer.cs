using Microsoft.EntityFrameworkCore;
using Phineas.Infrastructure.Persistence;

namespace Phineas.Infrastructure;

/// <summary>
/// Guarantees the PostgreSQL objects the application queries through raw SQL
/// exist, independently of the migration history.
///
/// Vehicle search folds accents with the <c>unaccent</c> extension. A database
/// provisioned by an older migration run, or a restored backup, can still be
/// missing it; a missing function turns every search into a 500. Creating it
/// here is idempotent (<c>CREATE EXTENSION IF NOT EXISTS</c>) and costs one
/// cheap catalog check per environment start.
/// </summary>
public static class DatabaseInitializer
{
    public static async Task EnsureExtensionsAsync(
        PhineasDbContext dbContext,
        CancellationToken cancellationToken = default)
    {
        await dbContext.Database.ExecuteSqlRawAsync(
            "CREATE EXTENSION IF NOT EXISTS unaccent;",
            cancellationToken);
    }
}
