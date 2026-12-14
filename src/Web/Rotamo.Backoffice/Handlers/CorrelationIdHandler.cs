namespace Rotamo.Backoffice.Handlers;

/// <summary>
/// Gives every call to an API a correlation id, sent in the <c>X-Correlation-Id</c> header and added to the logs written
/// while the call runs, so an action on a screen can be followed through the services.
/// </summary>
/// <param name="logger">The logger.</param>
public sealed class CorrelationIdHandler(ILogger<CorrelationIdHandler> logger) : DelegatingHandler
{
    /// <summary>The name of the header the services read.</summary>
    public const string HeaderName = "X-Correlation-Id";

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!request.Headers.Contains(HeaderName))
            request.Headers.Add(HeaderName, Guid.CreateVersion7().ToString("N"));

        var correlationId = request.Headers.GetValues(HeaderName).First();

        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
