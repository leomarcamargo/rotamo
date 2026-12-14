namespace Rotamo.Backoffice.Authentication.Constants;

/// <summary>The options a request carries from the typed client to the handlers of the HTTP pipeline.</summary>
public static class SessionRequestOptions
{
    /// <summary>
    /// The key of the session of the operator who makes the call. The handlers of <c>IHttpClientFactory</c> live in their
    /// own scope, not in the one of the circuit, so the typed client, which does, puts the key on each request.
    /// </summary>
    public static readonly HttpRequestOptionsKey<string> SessionKey = new(SessionClaimTypes.SessionKey);
}
