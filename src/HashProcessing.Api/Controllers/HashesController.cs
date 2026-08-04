using HashProcessing.Api.Models;
using HashProcessing.Api.Options;
using HashProcessing.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace HashProcessing.Api.Controllers;

[ApiController]
[Route("hashes")]
public sealed class HashesController(
    IHashGenerator hashGenerator,
    IHashPublisher hashPublisher,
    IHashStatsService hashStatsService,
    IOptions<HashGenerationOptions> generationOptions) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<GenerateHashesResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> GenerateAsync(CancellationToken cancellationToken)
    {
        var options = generationOptions.Value;

        var hashes = hashGenerator.Generate(options.Count);
        await hashPublisher.PublishAsync(hashes, cancellationToken);

        return Accepted(new GenerateHashesResponse(hashes.Count));
    }

    [HttpGet]
    [ProducesResponseType<HashesResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HashesResponse>> GetAsync(CancellationToken cancellationToken)
    {
        var response = await hashStatsService.GetDailyCountsAsync(cancellationToken);
        return Ok(response);
    }
}
