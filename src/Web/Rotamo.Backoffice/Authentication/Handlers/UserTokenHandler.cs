using System.Net.Http.Headers;
using Rotamo.Backoffice.Authentication.Abstractions;
using Rotamo.Backoffice.Authentication.Constants;
using Rotamo.Backoffice.Authentication.Exceptions;

namespace Rotamo.Backoffice.Authentication.Handlers;

/// <summary>
/// Sends the access token of the operator who makes the call, renewed when it is about to expire. The session comes
/// on the request (<see cref="SessionRequestOptions.SessionKey"/>), because this handler does not live in the scope of
/// the circuit that holds the session.
/// </summary>
/// <param name="userAccessTokenProvider">Gives the access token of a session.</param>
public sealed class UserTokenHandler(IUserAccessTokenProvider userAccessTokenProvider) : DelegatingHandler
{
    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // A call without a session must not go out without an identity.
        request.Options.TryGetValue(SessionRequestOptions.SessionKey, out var sessionKey);
        var hasSession = !string.IsNullOrEmpty(sessionKey);
        if (!hasSession)
            throw new SessionExpiredException();

        var accessToken = await userAccessTokenProvider.GetAccessTokenAsync(sessionKey!, cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        return await base.SendAsync(request, cancellationToken);
    }
}
