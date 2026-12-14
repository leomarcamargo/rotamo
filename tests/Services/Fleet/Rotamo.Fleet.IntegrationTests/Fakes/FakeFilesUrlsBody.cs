namespace Rotamo.Fleet.IntegrationTests.Fakes;

/// <summary>The body of the request for signed read URLs, as the fake Files service reads it.</summary>
/// <param name="FileIds">The files to read.</param>
public sealed record FakeFilesUrlsBody(IReadOnlyList<Guid> FileIds);
