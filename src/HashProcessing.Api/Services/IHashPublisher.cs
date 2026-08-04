namespace HashProcessing.Api.Services;

public interface IHashPublisher
{
    Task PublishAsync(IReadOnlyList<string> hashes, CancellationToken cancellationToken);
}
