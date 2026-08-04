using HashProcessing.Infrastructure.Data.Entities;

namespace HashProcessing.Infrastructure.Data.Repositories;

public interface IDailyHashCountRepository
{
    Task<IReadOnlyList<DailyHashCount>> GetAllAsync(CancellationToken cancellationToken);
}
