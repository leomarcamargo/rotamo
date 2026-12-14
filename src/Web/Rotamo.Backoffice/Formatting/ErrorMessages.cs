using Rotamo.Backoffice.ApiClients.Exceptions;
using Rotamo.Backoffice.Authentication.Exceptions;

namespace Rotamo.Backoffice.Formatting;

/// <summary>Turns the failures of a call to an API into what a page shows.</summary>
public static class ErrorMessages
{
    /// <summary>Tells whether a failure is one a page reports instead of crashing.</summary>
    /// <param name="exception">The failure.</param>
    /// <param name="cancellationToken">The token of the page. A call cancelled by it is not a failure.</param>
    /// <returns><see langword="true"/> when the page should show <see cref="Describe"/>.</returns>
    public static bool IsExpected(
        Exception exception,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
            return false;

        // The resilience handler gives up with a timeout or an open circuit, whose types live in the Polly namespaces.
        return exception is ApiException or SessionExpiredException or HttpRequestException or TimeoutException or OperationCanceledException ||
            exception.GetType().Namespace?.StartsWith("Polly", StringComparison.Ordinal) == true;
    }

    /// <summary>Describes a failure for the operator.</summary>
    /// <param name="exception">The failure.</param>
    /// <returns>The message and whether the operator has to sign in again.</returns>
    public static PageError Describe(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            SessionExpiredException => new PageError(exception.Message, SessionExpired: true),
            ApiException => new PageError(exception.Message, SessionExpired: false),
            _ => new PageError("A service did not answer. Try again shortly.", SessionExpired: false),
        };
    }
}
