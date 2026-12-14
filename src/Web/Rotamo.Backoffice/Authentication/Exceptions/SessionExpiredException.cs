namespace Rotamo.Backoffice.Authentication.Exceptions;

/// <summary>
/// The tokens of the signed-in operator are gone or could not be renewed, so the back office cannot call the APIs for
/// them. The operator has to sign in again.
/// </summary>
public sealed class SessionExpiredException : Exception
{
    private const string DefaultMessage = "Your session expired. Sign in again to continue.";

    /// <summary>Initializes a new instance of the <see cref="SessionExpiredException"/> class.</summary>
    public SessionExpiredException()
        : base(DefaultMessage)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SessionExpiredException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    public SessionExpiredException(string message)
        : base(message)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SessionExpiredException"/> class.</summary>
    /// <param name="message">What went wrong.</param>
    /// <param name="innerException">The failure that ended the session.</param>
    public SessionExpiredException(
        string message,
        Exception innerException)
        : base(message, innerException)
    {
    }
}
