namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Messages;

/// <summary>AMQP headers that the building block adds besides the envelope.</summary>
public static class MessagingHeaders
{
    /// <summary>How many times the message was already sent to a delay queue.</summary>
    public const string Attempt = "x-attempt";
}
