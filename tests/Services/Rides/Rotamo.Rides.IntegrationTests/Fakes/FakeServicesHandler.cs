namespace Rotamo.Rides.IntegrationTests.Fakes;

/// <summary>
/// The one handler behind every typed client of the API under test. It sends each request to the fake of the service
/// that the host name of the request points at, as service discovery does in the real system.
/// </summary>
/// <param name="fleetHandler">The fake Fleet, for the host <c>fleet</c>.</param>
/// <param name="accountsHandler">The fake Accounts, for the host <c>accounts</c>.</param>
public sealed class FakeServicesHandler(
    FakeFleetHandler fleetHandler,
    FakeAccountsHandler accountsHandler) : HttpMessageHandler
{
    private readonly HttpMessageInvoker _fleetInvoker = new(fleetHandler);
    private readonly HttpMessageInvoker _accountsInvoker = new(accountsHandler);

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var invoker = request.RequestUri!.Host switch
        {
            "fleet" => _fleetInvoker,
            "accounts" => _accountsInvoker,
            _ => throw new InvalidOperationException($"No fake service answers for the host '{request.RequestUri.Host}'."),
        };

        return invoker.SendAsync(request, cancellationToken);
    }
}
