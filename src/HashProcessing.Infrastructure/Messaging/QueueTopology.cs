using RabbitMQ.Client;

namespace HashProcessing.Infrastructure.Messaging;

public static class QueueTopology
{
    public static Task DeclareAsync(IChannel channel, string queueName, CancellationToken cancellationToken) =>
        channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);
}
