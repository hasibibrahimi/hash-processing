namespace HashProcessing.Infrastructure.Data.Entities;

public sealed class HashEntry
{
    public long Id { get; init; }

    public required DateOnly Date { get; init; }

    public required string Sha1 { get; init; }
}
