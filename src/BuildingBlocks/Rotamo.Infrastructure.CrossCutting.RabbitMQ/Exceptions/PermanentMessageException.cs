namespace Rotamo.Infrastructure.CrossCutting.RabbitMQ.Exceptions;

/// <summary>
/// A handler throws it when retrying cannot help, such as a payload that cannot be read or a rule that refuses the
/// message. The consumer sends the message straight to the dead-letter table.
/// </summary>
public sealed class PermanentMessageException : Exception
{
    public PermanentMessageException(string message)
        : base(message)
    {
    }

    public PermanentMessageException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
