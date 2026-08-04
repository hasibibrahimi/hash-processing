using System.ComponentModel.DataAnnotations;

namespace HashProcessing.Api.Options;

public sealed class HashGenerationOptions
{
    public const string SectionName = "HashGeneration";

    [Range(1, 10_000_000)]
    public int Count { get; init; } = 40_000;

    [Range(1, 1_000_000)]
    public int PublishBatchSize { get; init; } = 5_000;

    [Range(1, 64)]
    public int MaxPublishParallelism { get; init; } = 4;
}
