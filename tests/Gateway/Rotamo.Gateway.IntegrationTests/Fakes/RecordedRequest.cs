namespace Rotamo.Gateway.IntegrationTests.Fakes;

/// <summary>A request that reached a service behind the gateway.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Uri">The address the gateway called, with the service name as the host.</param>
/// <param name="Authorization">The <c>Authorization</c> header, or <see langword="null"/> when there was none.</param>
/// <param name="CorrelationId">The <c>X-Correlation-Id</c> header, or <see langword="null"/> when there was none.</param>
public sealed record RecordedRequest(
    HttpMethod Method,
    Uri Uri,
    string? Authorization,
    string? CorrelationId);
