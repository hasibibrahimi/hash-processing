using RabbitMQ.Client;

namespace HashProcessing.Infrastructure.Messaging;

public interface IRabbitMqConnectionProvider : IAsyncDisposable
{
    ValueTask<IConnection> GetConnectionAsync(CancellationToken cancellationToken);
}
