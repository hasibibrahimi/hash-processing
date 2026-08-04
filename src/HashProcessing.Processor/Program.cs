using HashProcessing.Infrastructure.Data;
using HashProcessing.Infrastructure.DependencyInjection;
using HashProcessing.Processor.Options;
using HashProcessing.Processor.Workers;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHashInfrastructure(builder.Configuration);

builder.Services
    .AddOptions<ConsumerOptions>()
    .Bind(builder.Configuration.GetSection(ConsumerOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddHostedService<HashConsumerService>();

var host = builder.Build();

await host.Services.ApplyMigrationsAsync();

await host.RunAsync();
