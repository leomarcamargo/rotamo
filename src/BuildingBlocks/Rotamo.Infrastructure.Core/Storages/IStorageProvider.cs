namespace Rotamo.Infrastructure.Core.Storages;

/// <summary>
/// Stores binary objects in private containers. Callers outside the service reach objects only through short-lived
/// signed URLs.
/// </summary>
public interface IStorageProvider
{
    /// <summary>Stores an object, replacing any existing one with the same name.</summary>
    /// <param name="container">The container name.</param>
    /// <param name="name">The object name inside the container.</param>
    /// <param name="content">The content to store.</param>
    /// <param name="contentType">The media type of the content.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    Task UploadAsync(
        string container,
        string name,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default);

    /// <summary>Opens an object for reading.</summary>
    /// <param name="container">The container name.</param>
    /// <param name="name">The object name inside the container.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The content stream, or <see langword="null"/> when the object does not exist.</returns>
    Task<Stream?> DownloadAsync(
        string container,
        string name,
        CancellationToken cancellationToken = default);

    /// <summary>Deletes an object.</summary>
    /// <param name="container">The container name.</param>
    /// <param name="name">The object name inside the container.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns><see langword="true"/> when the object existed and was deleted.</returns>
    Task<bool> DeleteAsync(
        string container,
        string name,
        CancellationToken cancellationToken = default);

    /// <summary>Lists the objects of a container.</summary>
    /// <param name="container">The container name.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The objects, or an empty list when the container does not exist.</returns>
    Task<IReadOnlyList<StoredObject>> ListAsync(
        string container,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a signed URL for one object.</summary>
    /// <param name="container">The container name.</param>
    /// <param name="name">The object name inside the container.</param>
    /// <param name="access">What the URL allows.</param>
    /// <param name="validity">How long the URL stays valid, counted from now.</param>
    /// <returns>The signed URL.</returns>
    Uri CreateSignedUrl(
        string container,
        string name,
        StorageAccess access,
        TimeSpan validity);
}
