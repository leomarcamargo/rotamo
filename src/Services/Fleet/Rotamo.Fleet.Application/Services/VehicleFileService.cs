using Microsoft.Extensions.Logging;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Application.Clients.Files;
using Rotamo.Fleet.Application.Services.Abstractions;

namespace Rotamo.Fleet.Application.Services;

/// <summary>The <see cref="IVehicleFileService"/> over <see cref="IFilesClient"/>.</summary>
/// <param name="filesClient">The client of the Files service.</param>
/// <param name="logger">The logger.</param>
public sealed partial class VehicleFileService(
    IFilesClient filesClient,
    ILogger<VehicleFileService> logger) : IVehicleFileService
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, Uri>> GetUrlsAsync(
        IEnumerable<Guid?> fileIds,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileIds);

        var ids = fileIds.OfType<Guid>().Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, Uri>();

        try
        {
            return await filesClient.GetUrlsAsync(ids, cancellationToken);
        }
        catch (DependencyUnavailableException exception)
        {
            // Reading a vehicle must not depend on the Files service: the photos are left out.
            LogUrlsUnavailable(exception, ids.Count);
            return new Dictionary<Guid, Uri>();
        }
        catch (HttpRequestException exception)
        {
            // Files refused the token of Fleet: a configuration problem that must be fixed, logged as an error.
            LogUrlsRefused(exception, ids.Count);
            return new Dictionary<Guid, Uri>();
        }
    }

    /// <inheritdoc />
    public async Task<Uri?> GetUrlAsync(
        Guid? fileId,
        CancellationToken cancellationToken)
    {
        if (fileId is null)
            return null;

        var urls = await GetUrlsAsync([fileId], cancellationToken);
        return urls.GetValueOrDefault(fileId.Value);
    }

    /// <inheritdoc />
    public async Task TryDeleteAsync(
        Guid? fileId,
        CancellationToken cancellationToken)
    {
        if (fileId is null)
            return;

        try
        {
            await filesClient.DeleteAsync(fileId.Value, cancellationToken);
        }
        catch (Exception exception) when (exception is DependencyUnavailableException or HttpRequestException)
        {
            LogDeleteFailed(exception, fileId.Value);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Files service could not sign the URLs of {Count} photo(s); they are left out of the answer")]
    private partial void LogUrlsUnavailable(
        Exception exception,
        int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "The Files service refused the request for the URLs of {Count} photo(s); check the client, the audience and the scopes of 'rotamo-fleet'")]
    private partial void LogUrlsRefused(
        Exception exception,
        int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The photo {FileId} is no longer used but could not be deleted")]
    private partial void LogDeleteFailed(
        Exception exception,
        Guid fileId);
}
