namespace Rotamo.Accounts.TestSupport.Fakes;

/// <summary>A file kept by <see cref="FakeFilesClient"/>.</summary>
/// <param name="Id">The file.</param>
/// <param name="Folder">The folder that holds it.</param>
/// <param name="OwnerId">The owner.</param>
/// <param name="FileName">The name it was uploaded with.</param>
/// <param name="Content">The bytes.</param>
public sealed record FakeStoredFile(
    Guid Id,
    string Folder,
    Guid OwnerId,
    string FileName,
    byte[] Content)
{
    /// <summary>Gets or sets whether the file was confirmed. A file that is not confirmed is still pending.</summary>
    public bool Confirmed { get; set; }
}
