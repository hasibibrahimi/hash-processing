using HashProcessing.Infrastructure.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HashProcessing.Infrastructure.Data.Repositories;

public sealed class DailyHashCountRepository(IDbContextFactory<HashesDbContext> dbContextFactory) : IDailyHashCountRepository
{
    public async Task<IReadOnlyList<DailyHashCount>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var db = await dbContextFactory.CreateDbContextAsync(cancellationToken);

        return await db.DailyHashCounts
            .AsNoTracking()
            .OrderBy(c => c.Date)
            .ToListAsync(cancellationToken);
    }
}
