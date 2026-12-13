using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.IntegrationTests.Extensions;
using Rotamo.Files.IntegrationTests.Fixtures;
using Rotamo.Files.TestSupport.Samples;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Security.TestSupport.Tokens;
using Shouldly;

namespace Rotamo.Files.IntegrationTests.Endpoints;

[Collection(FilesApiDefinition.Name)]
public sealed class FileEndpointTests(FilesApiFactory filesApiFactory)
{
    private const string ProfilePhotos = "profile-photos";
    private const string DriverLicenses = "driver-licenses";
    private const string FleetClient = ClientIds.Fleet;

    private readonly HttpClient _httpClient = filesApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UploadFile_ShouldStorePendingAndReturnCreated()
    {
        var ownerId = Guid.CreateVersion7();
        var bytes = SampleFiles.Png(300);

        var response = await UploadAsync(ProfilePhotos, ownerId, bytes, "me.png");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await response.ReadJsonAsync();
        var fileId = body.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldBe($"/api/v1/files/{fileId}");
        body.GetProperty("status").GetString().ShouldBe("Pending");
        body.GetProperty("contentType").GetString().ShouldBe("image/png");
        body.GetProperty("size").GetInt64().ShouldBe(300);
        body.GetProperty("ownerId").GetGuid().ShouldBe(ownerId);
        body.GetProperty("uploadedBy").GetString().ShouldBe(ClientIds.Accounts);
        body.TryGetProperty("url", out _).ShouldBeFalse();

        var stored = (await filesApiFactory.ReadFileAsync(fileId)).ShouldNotBeNull();
        stored.Status.ShouldBe(FileStatus.Pending);
        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldContain(stored.BlobName);
    }

    [Fact]
    public async Task UploadFile_WhenAnExecutableIsNamedAsAJpeg_ShouldReturnBadRequestAndStoreNothing()
    {
        var ownerId = Guid.CreateVersion7();

        var response = await UploadAsync(ProfilePhotos, ownerId, SampleFiles.Executable(), "photo.jpg", "image/jpeg");

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("file", out _).ShouldBeTrue();
        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldNotContain(name => name.StartsWith(ownerId.ToString("N"), StringComparison.Ordinal));
    }

    [Fact]
    public async Task UploadFile_WhenThePdfGoesToTheProfilePhotos_ShouldReturnBadRequest()
    {
        var response = await UploadAsync(ProfilePhotos, Guid.CreateVersion7(), SampleFiles.Pdf(), "scan.pdf", "application/pdf");

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadFile_WhenThePdfGoesToTheDriverLicenses_ShouldReturnCreated()
    {
        var response = await UploadAsync(DriverLicenses, Guid.CreateVersion7(), SampleFiles.Pdf(), "cnh.pdf", "application/pdf");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        (await response.ReadJsonAsync()).GetProperty("contentType").GetString().ShouldBe("application/pdf");
    }

    [Fact]
    public async Task UploadFile_WhenThePhotoIsOneByteOverTwoMegabytes_ShouldReturnBadRequestAndStoreNothing()
    {
        var ownerId = Guid.CreateVersion7();

        var response = await UploadAsync(ProfilePhotos, ownerId, SampleFiles.Jpeg((2 * 1024 * 1024) + 1), "big.jpg", "image/jpeg");

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldNotContain(name => name.StartsWith(ownerId.ToString("N"), StringComparison.Ordinal));
    }

    [Fact]
    public async Task UploadFile_WhenThePhotoHasExactlyTwoMegabytes_ShouldReturnCreated()
    {
        var response = await UploadAsync(ProfilePhotos, Guid.CreateVersion7(), SampleFiles.Jpeg(2 * 1024 * 1024), "max.jpg", "image/jpeg");

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task UploadFile_WhenTheClientMayNotWriteTheFolder_ShouldReturnForbidden()
    {
        using var request = UploadRequest(ProfilePhotos, Guid.CreateVersion7(), SampleFiles.Png(), "me.png", "image/png");
        request.WithService(FleetClient, Scopes.FilesWrite);

        var response = await _httpClient.SendAsync(request, Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UploadFile_WhenTheFolderIsWrittenByAnotherClient_ShouldReturnForbidden()
    {
        var response = await UploadAsync("vehicle-images", Guid.CreateVersion7(), SampleFiles.Jpeg(), "car.jpg", "image/jpeg");

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UploadFile_WhenTheFolderDoesNotExist_ShouldReturnBadRequest()
    {
        var response = await UploadAsync("receipts", Guid.CreateVersion7(), SampleFiles.Png(), "a.png", "image/png");

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("folder", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task UploadFile_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        using var request = UploadRequest(ProfilePhotos, Guid.CreateVersion7(), SampleFiles.Png(), "me.png", "image/png");

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UploadFile_WhenTheTokenHasOnlyTheReadScope_ShouldReturnForbidden()
    {
        using var request = UploadRequest(ProfilePhotos, Guid.CreateVersion7(), SampleFiles.Png(), "me.png", "image/png");
        request.WithService(ClientIds.Accounts, Scopes.FilesRead);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task UploadFile_WhenTheTokenIsForAnotherApi_ShouldReturnUnauthorized()
    {
        using var request = UploadRequest(ProfilePhotos, Guid.CreateVersion7(), SampleFiles.Png(), "me.png", "image/png");
        request.WithToken(TestTokenIssuer.ForService(
            ClientIds.Accounts,
            Audiences.FleetApi,
            Scopes.FilesWrite));

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetFile_ShouldReturnTheMetadata()
    {
        var fileId = await UploadAndGetIdAsync(ProfilePhotos);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/files/{fileId}");
        var response = await _httpClient.SendAsync(request.AsAccounts(), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("id").GetGuid().ShouldBe(fileId);
        body.GetProperty("sha256").GetString()!.Length.ShouldBe(64);
    }

    [Fact]
    public async Task GetFile_WhenTheFileDoesNotExist_ShouldReturnNotFound()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/files/{Guid.CreateVersion7()}");

        var response = await _httpClient.SendAsync(request.AsAccounts(), Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetFile_WhenTheClientMayNotUseTheFolder_ShouldReturnForbidden()
    {
        var fileId = await UploadAndGetIdAsync(ProfilePhotos);

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/files/{fileId}");
        var response = await _httpClient.SendAsync(request.WithService(FleetClient, Scopes.FilesRead), Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetFileUrls_ShouldReturnShortLivedUrlsThatServeTheContent()
    {
        var firstBytes = SampleFiles.Png(120);
        var secondBytes = SampleFiles.Jpeg(90);
        var first = await UploadAndGetIdAsync(ProfilePhotos, firstBytes);
        var second = await UploadAndGetIdAsync(DriverLicenses, secondBytes);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/files/urls")
        {
            Content = JsonContent.Create(new { fileIds = new[] { first, second, Guid.CreateVersion7() } }),
        };
        var response = await _httpClient.SendAsync(request.AsAccounts(), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var urls = (await response.ReadJsonAsync()).EnumerateArray().ToList();
        urls.Count.ShouldBe(2);

        var firstUrl = urls.Single(url => url.GetProperty("id").GetGuid() == first).GetProperty("url").GetString()!;
        var downloaded = await new HttpClient().GetAsync(firstUrl, Cancellation);
        downloaded.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await downloaded.Content.ReadAsByteArrayAsync(Cancellation)).ShouldBe(firstBytes);

        // The container is private: the address without its signature is refused.
        var anonymous = await new HttpClient().GetAsync(firstUrl[..firstUrl.IndexOf('?', StringComparison.Ordinal)], Cancellation);
        anonymous.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetFileUrls_WhenNoFileIsAsked_ShouldReturnBadRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/files/urls")
        {
            Content = JsonContent.Create(new { fileIds = Array.Empty<Guid>() }),
        };

        var response = await _httpClient.SendAsync(request.AsAccounts(), Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ConfirmFile_ShouldMakeTheFileActive()
    {
        var fileId = await UploadAndGetIdAsync(ProfilePhotos);

        var response = await ConfirmAsync(fileId);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadJsonAsync()).GetProperty("status").GetString().ShouldBe("Active");
        (await filesApiFactory.ReadFileAsync(fileId))!.Status.ShouldBe(FileStatus.Active);
    }

    [Fact]
    public async Task ConfirmFile_WhenTheTimeIsOver_ShouldReturnConflict()
    {
        var fileId = await UploadAndGetIdAsync(ProfilePhotos);
        await filesApiFactory.ExpireAsync(fileId);

        var response = await ConfirmAsync(fileId);

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ConfirmFile_WhenTheFileDoesNotExist_ShouldReturnNotFound()
    {
        var response = await ConfirmAsync(Guid.CreateVersion7());

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteFile_ShouldRemoveTheBlobAndHideTheFile()
    {
        var fileId = await UploadAndGetIdAsync(ProfilePhotos);
        var blobName = (await filesApiFactory.ReadFileAsync(fileId))!.BlobName;

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/files/{fileId}");
        var response = await _httpClient.SendAsync(request.AsAccounts(), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldNotContain(blobName);
        (await filesApiFactory.ReadFileAsync(fileId))!.Status.ShouldBe(FileStatus.Deleted);

        using var get = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/files/{fileId}");
        (await _httpClient.SendAsync(get.AsAccounts(), Cancellation)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteFile_WhenItIsRepeated_ShouldReturnNoContentAgain()
    {
        var fileId = await UploadAndGetIdAsync(ProfilePhotos);

        using var first = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/files/{fileId}");
        await _httpClient.SendAsync(first.AsAccounts(), Cancellation);
        using var second = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/files/{fileId}");
        var response = await _httpClient.SendAsync(second.AsAccounts(), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task DeleteFile_WhenTheClientMayNotUseTheFolder_ShouldReturnForbiddenAndKeepTheBlob()
    {
        var fileId = await UploadAndGetIdAsync(ProfilePhotos);
        var blobName = (await filesApiFactory.ReadFileAsync(fileId))!.BlobName;

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/files/{fileId}");
        var response = await _httpClient.SendAsync(request.WithService(FleetClient, Scopes.FilesDelete), Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
        (await filesApiFactory.ReadBlobNamesAsync(ProfilePhotos)).ShouldContain(blobName);
    }

    [Fact]
    public async Task DeleteFilesByOwner_ShouldDeleteTheFilesOfTheOwnerInTheFolderOnly()
    {
        var ownerId = Guid.CreateVersion7();
        var photo = await UploadAndGetIdAsync(ProfilePhotos, ownerId: ownerId);
        var licence = await UploadAndGetIdAsync(DriverLicenses, ownerId: ownerId);
        var otherOwner = await UploadAndGetIdAsync(ProfilePhotos);

        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/files?ownerId={ownerId}&folder={ProfilePhotos}");
        var response = await _httpClient.SendAsync(request.AsAccounts(), Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await filesApiFactory.ReadFileAsync(photo))!.Status.ShouldBe(FileStatus.Deleted);
        (await filesApiFactory.ReadFileAsync(licence))!.Status.ShouldBe(FileStatus.Pending);
        (await filesApiFactory.ReadFileAsync(otherOwner))!.Status.ShouldBe(FileStatus.Pending);
    }

    [Fact]
    public async Task DeleteFilesByOwner_WhenTheClientMayNotUseTheFolder_ShouldReturnForbidden()
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, $"/api/v1/files?ownerId={Guid.CreateVersion7()}&folder={ProfilePhotos}");

        var response = await _httpClient.SendAsync(request.WithService(FleetClient, Scopes.FilesDelete), Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.Forbidden);
    }

    private async Task<Guid> UploadAndGetIdAsync(
        string folder,
        byte[]? bytes = null,
        Guid? ownerId = null)
    {
        var response = await UploadAsync(folder, ownerId ?? Guid.CreateVersion7(), bytes ?? SampleFiles.Png(), "file.png");
        response.StatusCode.ShouldBe(HttpStatusCode.Created);

        return (await response.ReadJsonAsync()).GetProperty("id").GetGuid();
    }

    private async Task<HttpResponseMessage> ConfirmAsync(Guid fileId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/files/{fileId}/confirmation");
        return await _httpClient.SendAsync(request.AsAccounts(), Cancellation);
    }

    private async Task<HttpResponseMessage> UploadAsync(
        string folder,
        Guid ownerId,
        byte[] bytes,
        string fileName,
        string contentType = "image/png")
    {
        using var request = UploadRequest(folder, ownerId, bytes, fileName, contentType);
        return await _httpClient.SendAsync(request.AsAccounts(), Cancellation);
    }

    private static HttpRequestMessage UploadRequest(
        string folder,
        Guid ownerId,
        byte[] bytes,
        string fileName,
        string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        return new HttpRequestMessage(HttpMethod.Post, "/api/v1/files")
        {
            Content = new MultipartFormDataContent
            {
                { new StringContent(folder), "folder" },
                { new StringContent(ownerId.ToString()), "ownerId" },
                { file, "file", fileName },
            },
        };
    }
}
