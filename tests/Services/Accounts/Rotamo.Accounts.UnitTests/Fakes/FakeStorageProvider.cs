using Rotamo.Infrastructure.Core.Storages;

namespace Rotamo.Accounts.UnitTests.Fakes;

/// <summary>A blob storage in memory that records what was stored and deleted.</summary>
public sealed class FakeStorageProvider : IStorageProvider
{
    private readonly Dictionary<(string Container, string Name), (byte[] Content, string ContentType, DateTimeOffset CreatedAt)> _objects = [];

    /// <summary>Gets or sets what the clock says when an object is stored.</summary>
    public DateTimeOffset Now { get; set; } = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Gets or sets whether every delete fails, as when the storage is unreachable.</summary>
    public bool FailDeletes { get; set; }

    /// <summary>Gets or sets whether every upload fails.</summary>
    public bool FailUploads { get; set; }

    /// <summary>Gets the names of the objects stored in a container.</summary>
    /// <param name="container">The container name.</param>
    /// <returns>The names.</returns>
    public IReadOnlyList<string> NamesIn(string container) =>
        [.. _objects.Keys.Where(key => key.Container == container).Select(key => key.Name)];

    /// <summary>Gets the media type an object was stored with.</summary>
    /// <param name="container">The container name.</param>
    /// <param name="name">The object name.</param>
    /// <returns>The media type.</returns>
    public string ContentTypeOf(
        string container,
        string name) => _objects[(container, name)].ContentType;

    /// <summary>Puts an object in the storage as if it had been stored at a given time.</summary>
    /// <param name="container">The container name.</param>
    /// <param name="name">The object name.</param>
    /// <param name="createdAt">When the object was created.</param>
    public void Add(
        string container,
        string name,
        DateTimeOffset createdAt) => _objects[(container, name)] = ([], "application/octet-stream", createdAt);

    public async Task UploadAsync(
        string container,
        string name,
        Stream content,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        if (FailUploads)
            throw new IOException("The storage is unreachable.");

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        _objects[(container, name)] = (buffer.ToArray(), contentType, Now);
    }

    public Task<Stream?> DownloadAsync(
        string container,
        string name,
        CancellationToken cancellationToken = default)
    {
        var found = _objects.TryGetValue((container, name), out var stored);
        Stream? content = found ? new MemoryStream(stored.Content) : null;
        return Task.FromResult(content);
    }

    public Task<bool> DeleteAsync(
        string container,
        string name,
        CancellationToken cancellationToken = default)
    {
        if (FailDeletes)
            return Task.FromException<bool>(new IOException("The storage is unreachable."));

        return Task.FromResult(_objects.Remove((container, name)));
    }

    public Task<IReadOnlyList<StoredObject>> ListAsync(
        string container,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<StoredObject>>(
            [.. _objects
                .Where(entry => entry.Key.Container == container)
                .Select(entry => new StoredObject(entry.Key.Name, entry.Value.CreatedAt))]);

    public Uri CreateSignedUrl(
        string container,
        string name,
        StorageAccess access,
        TimeSpan validity) =>
        new($"http://storage.internal:10000/devstoreaccount1/{container}/{name}?sig=fake&se={validity.TotalSeconds}");
}
