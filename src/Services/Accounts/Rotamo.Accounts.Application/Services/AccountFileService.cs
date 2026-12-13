using Microsoft.Extensions.Logging;
using Rotamo.Accounts.Application.Clients.Files;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Domain.Core.Exceptions;

namespace Rotamo.Accounts.Application.Services;

/// <summary>The <see cref="IAccountFileService"/> over <see cref="IFilesClient"/>.</summary>
/// <param name="filesClient">The client of the Files service.</param>
/// <param name="logger">The logger.</param>
public sealed partial class AccountFileService(
    IFilesClient filesClient,
    ILogger<AccountFileService> logger) : IAccountFileService
{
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
            // Reading an account must not depend on the Files service: the files are left out.
            LogUrlsUnavailable(exception, ids.Count);
            return new Dictionary<Guid, Uri>();
        }
        catch (HttpRequestException exception)
        {
            // Files refused the token of Accounts: a configuration problem that must be fixed, but it must not stop
            // every person from reading their account, so it is logged as an error and the files are left out.
            LogUrlsRefused(exception, ids.Count);
            return new Dictionary<Guid, Uri>();
        }
    }

    /// <inheritdoc />
    public async Task<bool> TryDeleteAsync(
        Guid? fileId,
        CancellationToken cancellationToken)
    {
        if (fileId is null)
            return true;

        try
        {
            await filesClient.DeleteAsync(fileId.Value, cancellationToken);
            return true;
        }
        catch (DependencyUnavailableException exception)
        {
            LogDeleteFailed(exception, fileId.Value);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The Files service could not sign the URLs of {Count} file(s); they are left out of the answer")]
    private partial void LogUrlsUnavailable(
        Exception exception,
        int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "The Files service refused the request for the URLs of {Count} file(s); check the client, the audience and the scopes of 'rotamo-accounts'")]
    private partial void LogUrlsRefused(
        Exception exception,
        int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The file {FileId} is no longer used but could not be deleted")]
    private partial void LogDeleteFailed(
        Exception exception,
        Guid fileId);
}
