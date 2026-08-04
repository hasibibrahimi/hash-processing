using HashProcessing.Infrastructure.Data;
using HashProcessing.Infrastructure.Data.Repositories;
using HashProcessing.Infrastructure.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HashProcessing.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddHashInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("HashesDb")
            ?? throw new InvalidOperationException("Connection string 'HashesDb' is not configured.");

        var serverVersion = new MariaDbServerVersion(new Version(10, 11));

        services.AddDbContextFactory<HashesDbContext>(options => options.UseMySql(connectionString, serverVersion));

        services.AddScoped<IDailyHashCountRepository, DailyHashCountRepository>();
        services.AddSingleton<IHashBatchRepository, HashBatchRepository>();

        services
            .AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IRabbitMqConnectionProvider, RabbitMqConnectionProvider>();

        return services;
    }
}
