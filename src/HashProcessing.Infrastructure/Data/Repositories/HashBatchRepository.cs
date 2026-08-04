using HashProcessing.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HashProcessing.Infrastructure.Data.Repositories;

public sealed class HashBatchRepository(IDbContextFactory<HashesDbContext> dbContextFactory) : IHashBatchRepository
{
    public async Task SaveBatchAsync(
        IReadOnlyCollection<string> sha1Hashes,
        DateOnly date,
        CancellationToken cancellationToken)
    {
        if (sha1Hashes.Count == 0)
        {
            return;
        }

        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        db.Hashes.AddRange(sha1Hashes.Select(sha1 => new HashEntry { Date = date, Sha1 = sha1 }));
        await db.SaveChangesAsync(cancellationToken);

        var count = sha1Hashes.Count;
        await db.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO daily_hash_counts (`date`, `count`)
             VALUES ({date}, {count})
             ON DUPLICATE KEY UPDATE `count` = `count` + {count}
             """,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
