using System.Text;

namespace Rotamo.Accounts.IntegrationTests.Fakes;

/// <summary>One field or file of a multipart form that <see cref="FakeFilesHandler"/> reads.</summary>
/// <param name="Content">The bytes of the part.</param>
/// <param name="FileName">The file name, when the part is a file.</param>
public sealed record FakeMultipartPart(
    byte[] Content,
    string? FileName)
{
    /// <summary>Gets the content read as UTF-8 text, for the plain fields.</summary>
    public string Text => Encoding.UTF8.GetString(Content);
}
