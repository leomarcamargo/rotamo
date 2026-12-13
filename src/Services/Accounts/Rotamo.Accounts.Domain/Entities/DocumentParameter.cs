using Rotamo.Domain.Core.Entities;

namespace Rotamo.Accounts.Domain.Entities;

/// <summary>One parameter of a <see cref="Document"/>, kept as a key and a value. Only the document creates them.</summary>
public sealed class DocumentParameter : AuditableEntity
{
    // Used by Entity Framework.
    private DocumentParameter()
    {
    }

    /// <summary>The identifier.</summary>
    public Guid Id { get; private set; }

    /// <summary>The document the parameter belongs to.</summary>
    public Guid DocumentId { get; private set; }

    /// <summary>The name of the parameter, one of <see cref="Constants.DocumentParameterNames"/>.</summary>
    public string Key { get; private set; } = string.Empty;

    /// <summary>The value of the parameter.</summary>
    public string Value { get; private set; } = string.Empty;

    internal static DocumentParameter Create(
        Guid documentId,
        string key,
        string value) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            DocumentId = documentId,
            Key = key,
            Value = value,
        };
}
