using System.ComponentModel.DataAnnotations;

namespace HashProcessing.Infrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    [Required]
    public string HostName { get; init; } = "localhost";

    [Range(1, 65535)]
    public int Port { get; init; } = 5672;

    [Required]
    public string UserName { get; init; } = "guest";

    [Required]
    public string Password { get; init; } = "guest";

    public string VirtualHost { get; init; } = "/";

    [Required]
    public string QueueName { get; init; } = "hashes";
}
