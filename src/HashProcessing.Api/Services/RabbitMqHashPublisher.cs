using System.Text;
using HashProcessing.Api.Options;
using HashProcessing.Infrastructure.Messaging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace HashProcessing.Api.Services;

public sealed class RabbitMqHashPublisher(
    IRabbitMqConnectionProvider connectionProvider,
    IOptions<RabbitMqOptions> rabbitOptions,
    IOptions<HashGenerationOptions> generationOptions,
    ILogger<RabbitMqHashPublisher> logger) : IHashPublisher
{
    private readonly RabbitMqOptions _rabbit = rabbitOptions.Value;
    private readonly HashGenerationOptions _options = generationOptions.Value;

    public async Task PublishAsync(IReadOnlyList<string> hashes, CancellationToken cancellationToken)
    {
        var connection = await connectionProvider.GetConnectionAsync(cancellationToken);
        var batches = hashes.Chunk(_options.PublishBatchSize).ToList();

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = _options.MaxPublishParallelism,
            CancellationToken = cancellationToken
        };

        await Parallel.ForEachAsync(batches, parallelOptions, async (batch, token) =>
        {
            await using var channel = await connection.CreateChannelAsync(
                new CreateChannelOptions(
                    publisherConfirmationsEnabled: true,
                    publisherConfirmationTrackingEnabled: true),
                token);

            await QueueTopology.DeclareAsync(channel, _rabbit.QueueName, token);

            var properties = new BasicProperties { Persistent = true };

            foreach (var hash in batch)
            {
                await channel.BasicPublishAsync(
                    exchange: string.Empty,
                    routingKey: _rabbit.QueueName,
                    mandatory: false,
                    basicProperties: properties,
                    body: Encoding.UTF8.GetBytes(hash),
                    cancellationToken: token);
            }
        });

        logger.LogInformation(
            "Published {HashCount} hashes to queue '{Queue}' in {BatchCount} parallel batches.",
            hashes.Count, _rabbit.QueueName, batches.Count);
    }
}
