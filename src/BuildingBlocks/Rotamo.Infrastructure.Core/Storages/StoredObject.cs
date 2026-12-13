namespace Rotamo.Infrastructure.Core.Storages;

/// <summary>An object found in a container.</summary>
/// <param name="Name">The object name inside the container.</param>
/// <param name="CreatedAt">When the object was created.</param>
public sealed record StoredObject(
    string Name,
    DateTimeOffset CreatedAt);
