using System.Net;

namespace Rotamo.Backoffice.ApiClients.Exceptions;

/// <summary>An API answered with an error. The message is the one the operator can read.</summary>
public sealed class ApiException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="ApiException"/> class.</summary>
    /// <param name="statusCode">The HTTP status the API answered.</param>
    /// <param name="message">What went wrong, in words an operator understands.</param>
    public ApiException(
        HttpStatusCode statusCode,
        string message)
        : base(message) =>
        StatusCode = statusCode;

    /// <summary>Gets the HTTP status the API answered.</summary>
    public HttpStatusCode StatusCode { get; }
}
