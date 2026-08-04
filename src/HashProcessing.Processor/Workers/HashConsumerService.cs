using System.Text;
using System.Threading.Channels;
using HashProcessing.Infrastructure.Data.Repositories;
using HashProcessing.Infrastructure.Messaging;
using HashProcessing.Processor.Options;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace HashProcessing.Processor.Workers;

public sealed class HashConsumerService(
    IRabbitMqConnectionProvider connectionProvider,
    IHashBatchRepository repository,
    IOptions<RabbitMqOptions> rabbitOptions,
    IOptions<ConsumerOptions> consumerOptions,
    ILogger<HashConsumerService> logger) : BackgroundService
{
    private readonly RabbitMqOptions _rabbit = rabbitOptions.Value;
    private readonly ConsumerOptions _options = consumerOptions.Value;

    private sealed record PendingHash(string Sha1, ulong DeliveryTag);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var connection = await ConnectWithRetryAsync(stoppingToken);

        logger.LogInformation(
            "Starting {ConsumerCount} parallel consumers on queue '{Queue}'.",
            _options.DegreeOfParallelism, _rabbit.QueueName);

        var consumers = Enumerable
            .Range(0, _options.DegreeOfParallelism)
            .Select(index => RunConsumerAsync(connection, index, stoppingToken))
            .ToArray();

        await Task.WhenAll(consumers);
    }

    private async Task<IConnection> ConnectWithRetryAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                return await connectionProvider.GetConnectionAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "RabbitMQ is not reachable yet; retrying in 5 seconds.");
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
        }
    }

    private async Task RunConsumerAsync(IConnection connection, int consumerIndex, CancellationToken cancellationToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await QueueTopology.DeclareAsync(channel, _rabbit.QueueName, cancellationToken);
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _options.PrefetchCount,
            global: false,
            cancellationToken: cancellationToken);

        var buffer = Channel.CreateBounded<PendingHash>(new BoundedChannelOptions(_options.PrefetchCount * 2)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait
        });

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            var sha1 = Encoding.UTF8.GetString(eventArgs.Body.Span);
            await buffer.Writer.WriteAsync(new PendingHash(sha1, eventArgs.DeliveryTag), cancellationToken);
        };

        var consumerTag = await channel.BasicConsumeAsync(
            queue: _rabbit.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        logger.LogInformation("Consumer {ConsumerIndex} started (tag: {ConsumerTag}).", consumerIndex, consumerTag);

        try
        {
            await FlushLoopAsync(channel, buffer.Reader, consumerIndex, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Consumer {ConsumerIndex} stopping.", consumerIndex);
        }
    }

    private async Task FlushLoopAsync(
        IChannel channel,
        ChannelReader<PendingHash> reader,
        int consumerIndex,
        CancellationToken cancellationToken)
    {
        var flushInterval = TimeSpan.FromMilliseconds(_options.FlushIntervalMilliseconds);
        var batch = new List<PendingHash>(_options.BatchSize);

        while (await reader.WaitToReadAsync(cancellationToken))
        {
            var deadline = DateTime.UtcNow + flushInterval;

            while (batch.Count < _options.BatchSize)
            {
                if (reader.TryRead(out var pending))
                {
                    batch.Add(pending);
                    continue;
                }

                var remaining = deadline - DateTime.UtcNow;
                if (remaining <= TimeSpan.Zero)
                {
                    break;
                }

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                timeout.CancelAfter(remaining);
                try
                {
                    if (!await reader.WaitToReadAsync(timeout.Token))
                    {
                        break;
                    }
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    break;
                }
            }

            if (batch.Count > 0)
            {
                await PersistBatchAsync(channel, batch, consumerIndex, cancellationToken);
                batch.Clear();
            }
        }
    }

    private async Task PersistBatchAsync(
        IChannel channel,
        List<PendingHash> batch,
        int consumerIndex,
        CancellationToken cancellationToken)
    {
        var date = DateOnly.FromDateTime(DateTime.UtcNow);
        var lastDeliveryTag = batch[^1].DeliveryTag;

        try
        {
            var sha1Hashes = batch.Select(p => p.Sha1).ToList();
            await repository.SaveBatchAsync(sha1Hashes, date, cancellationToken);

            await channel.BasicAckAsync(lastDeliveryTag, multiple: true, cancellationToken);

            logger.LogDebug("Consumer {ConsumerIndex} persisted {Count} hashes.", consumerIndex, batch.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex,
                "Consumer {ConsumerIndex} failed to persist a batch of {Count} messages; requeueing.",
                consumerIndex, batch.Count);

            await channel.BasicNackAsync(lastDeliveryTag, multiple: true, requeue: true, cancellationToken);
        }
    }
}
