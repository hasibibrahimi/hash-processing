using HashProcessing.Api.Models;
using HashProcessing.Infrastructure.Data.Repositories;

namespace HashProcessing.Api.Services;

public sealed class HashStatsService(IDailyHashCountRepository repository) : IHashStatsService
{
    public async Task<HashesResponse> GetDailyCountsAsync(CancellationToken cancellationToken)
    {
        var counts = await repository.GetAllAsync(cancellationToken);

        var items = counts
            .Select(c => new DailyHashCountDto(c.Date, c.Count))
            .ToList();

        return new HashesResponse(items);
    }
}
