namespace Rotamo.Accounts.IntegrationTests.Fakes;

/// <summary>The body of the request for signed URLs that <see cref="FakeFilesHandler"/> reads.</summary>
/// <param name="FileIds">The files to sign.</param>
public sealed record FakeFilesUrlsBody(List<Guid> FileIds);
