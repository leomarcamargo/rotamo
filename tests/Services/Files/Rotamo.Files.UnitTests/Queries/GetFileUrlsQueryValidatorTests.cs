using Rotamo.Files.Application.Queries.GetFileUrls;
using Rotamo.Files.TestSupport.Options;
using Shouldly;

namespace Rotamo.Files.UnitTests.Queries;

public sealed class GetFileUrlsQueryValidatorTests
{
    private readonly GetFileUrlsQueryValidator _getFileUrlsQueryValidator = new();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ValidateAsync_WhenTooManyFilesAreAsked_ShouldFail()
    {
        var ids = Enumerable.Range(0, GetFileUrlsQueryValidator.MaximumFiles + 1).Select(_ => Guid.CreateVersion7()).ToList();

        var result = await _getFileUrlsQueryValidator.ValidateAsync(
            new GetFileUrlsQuery(ids, TestFilesOptions.AccountsClient),
            Cancellation);

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WhenNoFileIsAsked_ShouldFail()
    {
        var result = await _getFileUrlsQueryValidator.ValidateAsync(
            new GetFileUrlsQuery([], TestFilesOptions.AccountsClient),
            Cancellation);

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public async Task ValidateAsync_WhenTheLimitIsReached_ShouldSucceed()
    {
        var ids = Enumerable.Range(0, GetFileUrlsQueryValidator.MaximumFiles).Select(_ => Guid.CreateVersion7()).ToList();

        var result = await _getFileUrlsQueryValidator.ValidateAsync(
            new GetFileUrlsQuery(ids, TestFilesOptions.AccountsClient),
            Cancellation);

        result.IsValid.ShouldBeTrue();
    }
}
