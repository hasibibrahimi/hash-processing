using System.ComponentModel.DataAnnotations;

namespace HashProcessing.Processor.Options;

public sealed class ConsumerOptions
{
    public const string SectionName = "Consumer";

    [Range(1, 64)]
    public int DegreeOfParallelism { get; init; } = 4;

    [Range(1, 10_000)]
    public ushort PrefetchCount { get; init; } = 500;

    [Range(1, 10_000)]
    public int BatchSize { get; init; } = 250;

    [Range(10, 60_000)]
    public int FlushIntervalMilliseconds { get; init; } = 200;
}
