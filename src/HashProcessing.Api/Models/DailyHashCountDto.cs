namespace HashProcessing.Api.Models;

public sealed record DailyHashCountDto(DateOnly Date, long Count);
