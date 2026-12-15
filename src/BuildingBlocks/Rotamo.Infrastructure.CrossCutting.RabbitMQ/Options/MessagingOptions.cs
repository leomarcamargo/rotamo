namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Options;

/// <summary>Settings shared by the publisher and the consumers of a service.</summary>
public sealed class MessagingOptions
{
    /// <summary>Gets or sets the name of the service, written to the <c>source</c> of every envelope it publishes.</summary>
    public string Source { get; set; } = string.Empty;
}
