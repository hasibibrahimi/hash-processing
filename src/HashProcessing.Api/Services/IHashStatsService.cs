using HashProcessing.Api.Models;

namespace HashProcessing.Api.Services;

public interface IHashStatsService
{
    Task<HashesResponse> GetDailyCountsAsync(CancellationToken cancellationToken);
}
