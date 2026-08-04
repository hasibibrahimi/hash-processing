namespace HashProcessing.Api.Models;

public sealed record HashesResponse(IReadOnlyList<DailyHashCountDto> Hashes);
