using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Files.Application.Services.Abstractions;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.IntegrationTests.Extensions;
using Rotamo.Files.IntegrationTests.Fixtures;
using Rotamo.Files.TestSupport.Samples;
using Shouldly;

namespace Rotamo.Files.IntegrationTests.Services;

[Collection(FilesApiDefinition.Name)]
public sealed class FileCleanerTests(FilesApiFactory filesApiFactory)
{
    private const string ProfilePhotos = "profile-photos";

    private readonly HttpClient _httpClient = filesApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CleanAsync_WhenAnUploadWasNeverConfirmed_ShouldDeleteItsBlobAndItsRecord()
    {
        var fileId = await UploadAsync();
        var blobName = (await filesApiFactory.ReadFileAsync(fileId))!.BlobName;
        await filesApiFactory.ExpireAsync(fileId);

        await CleanAsync();

        (await filesApiFactory.ReadFileAsync(fileId))!.Status.ShouldBe(FileStatus.Deleted);
        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldNotContain(blobName);
    }

    [Fact]
    public async Task CleanAsync_WhenTheUploadWasConfirmed_ShouldKeepIt()
    {
        var fileId = await UploadAsync();
        var blobName = (await filesApiFactory.ReadFileAsync(fileId))!.BlobName;

        using var confirmation = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/files/{fileId}/confirmation");
        (await _httpClient.SendAsync(confirmation.AsAccounts(), Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

        await CleanAsync();

        (await filesApiFactory.ReadFileAsync(fileId))!.Status.ShouldBe(FileStatus.Active);
        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldContain(blobName);
    }

    [Fact]
    public async Task CleanAsync_WhenTheUploadIsStillWaiting_ShouldKeepIt()
    {
        var fileId = await UploadAsync();

        await CleanAsync();

        (await filesApiFactory.ReadFileAsync(fileId))!.Status.ShouldBe(FileStatus.Pending);
    }

    [Fact]
    public async Task CleanAsync_WhenABlobHasNoRecord_ShouldDeleteIt()
    {
        var orphan = $"{Guid.CreateVersion7():N}/{Guid.CreateVersion7():N}.jpg";
        await filesApiFactory.StoreOrphanBlobAsync(ProfilePhotos, orphan);

        // The grace period of the test is one second, so the orphan must be older than that.
        await Task.Delay(TimeSpan.FromSeconds(2), Cancellation);
        await CleanAsync();

        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldNotContain(orphan);
    }

    [Fact]
    public async Task CleanAsync_WhenABlobHasARecord_ShouldNotDeleteItAsAnOrphan()
    {
        var fileId = await UploadAsync();
        var blobName = (await filesApiFactory.ReadFileAsync(fileId))!.BlobName;

        await Task.Delay(TimeSpan.FromSeconds(2), Cancellation);
        await CleanAsync();

        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldContain(blobName);
    }

    private async Task CleanAsync()
    {
        await using var scope = filesApiFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IFileCleaner>().CleanAsync(Cancellation);
    }

    private async Task<Guid> UploadAsync()
    {
        var file = new ByteArrayContent(SampleFiles.Png());
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/files")
        {
            Content = new MultipartFormDataContent
            {
                { new StringContent(ProfilePhotos), "folder" },
                { new StringContent(Guid.CreateVersion7().ToString()), "ownerId" },
                { file, "file", "me.png" },
            },
        };

        var response = await _httpClient.SendAsync(request.AsAccounts(), Cancellation);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await response.ReadJsonAsync()).GetProperty("id").GetGuid();
    }
}
