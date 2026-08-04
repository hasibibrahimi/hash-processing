using HashProcessing.Api.Options;
using HashProcessing.Api.Services;
using HashProcessing.Infrastructure.Data;
using HashProcessing.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddHashInfrastructure(builder.Configuration);

builder.Services
    .AddOptions<HashGenerationOptions>()
    .Bind(builder.Configuration.GetSection(HashGenerationOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<IHashGenerator, RandomSha1HashGenerator>();
builder.Services.AddSingleton<IHashPublisher, RabbitMqHashPublisher>();
builder.Services.AddScoped<IHashStatsService, HashStatsService>();

var app = builder.Build();

await app.Services.ApplyMigrationsAsync();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "HashProcessing API v1");
});
app.MapControllers();

app.Run();
