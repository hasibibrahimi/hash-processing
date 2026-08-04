namespace HashProcessing.Infrastructure.Data.Entities;

public sealed class DailyHashCount
{
    public required DateOnly Date { get; init; }

    public long Count { get; init; }
}
