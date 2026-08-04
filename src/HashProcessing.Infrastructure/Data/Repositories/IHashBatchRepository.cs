namespace HashProcessing.Infrastructure.Data.Repositories;

public interface IHashBatchRepository
{
    Task SaveBatchAsync(IReadOnlyCollection<string> sha1Hashes, DateOnly date, CancellationToken cancellationToken);
}
