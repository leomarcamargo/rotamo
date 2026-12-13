using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fakes;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

[Collection(AccountsApiDefinition.Name)]
public sealed class PhotoEndpointTests(AccountsApiFactory accountsApiFactory)
{
    private readonly HttpClient _httpClient = accountsApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private FakeFilesClient Files => accountsApiFactory.FilesHandler.Store;

    [Theory]
    [InlineData("jpg", "image/jpeg")]
    [InlineData("png", "image/png")]
    [InlineData("webp", "image/webp")]
    public async Task UploadPhoto_WhenTheFileIsAnImage_ShouldSendItToFilesAndReturnItsUrl(
        string extension,
        string contentType)
    {
        var accountId = await CreateAccountAsync();
        var bytes = extension switch
        {
            "jpg" => SampleImages.Jpeg(200),
            "png" => SampleImages.Png(200),
            _ => SampleImages.Webp(200),
        };

        var response = await UploadAsync(accountId, bytes, $"photo.{extension}", contentType);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadJsonAsync()).GetProperty("photoUrl").GetString().ShouldNotBeNull();

        var file = Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldHaveSingleItem();
        file.Content.ShouldBe(bytes);
        file.FileName.ShouldBe($"photo.{extension}");
        file.Confirmed.ShouldBeTrue();
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoFileId.ShouldBe(file.Id);
    }

    [Fact]
    public async Task UploadPhoto_ShouldCallFilesWithTheTokenOfTheAccountsClientAndTheScopesOfEachCall()
    {
        var accountId = await CreateAccountAsync();

        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");

        accountsApiFactory.FilesHandler.LastAuthorization.ShouldNotBeNull().ShouldContain(FakeClientCredentialsTokenProvider.Token);
        var scopes = accountsApiFactory.TokenProvider.RequestedScopes.ToList();
        scopes.ShouldContain($"{Audiences.FilesApi} {Scopes.FilesWrite}");
        scopes.ShouldContain($"{Audiences.FilesApi} {Scopes.FilesRead}");
    }

    [Fact]
    public async Task UploadPhoto_WhenAnExecutableIsNamedAsAJpeg_ShouldReturnBadRequestAndStoreNothing()
    {
        var accountId = await CreateAccountAsync();

        var response = await UploadAsync(accountId, SampleImages.Executable(), "photo.jpg", "image/jpeg");

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("file", out _).ShouldBeTrue();
        Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldBeEmpty();
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoFileId.ShouldBeNull();
    }

    [Fact]
    public async Task UploadPhoto_WhenTheFileHasExactlyTwoMegabytes_ShouldStoreIt()
    {
        var accountId = await CreateAccountAsync();

        var response = await UploadAsync(accountId, SampleImages.Jpeg(UploadLimits.ProfilePhotoBytes), "photo.jpg", "image/jpeg");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task UploadPhoto_WhenTheFileIsOneByteOverTwoMegabytes_ShouldReturnBadRequestAndSendNothing()
    {
        var accountId = await CreateAccountAsync();

        var response = await UploadAsync(accountId, SampleImages.Jpeg(UploadLimits.ProfilePhotoBytes + 1), "photo.jpg", "image/jpeg");

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("length", out _).ShouldBeTrue();
        Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldBeEmpty();
    }

    [Fact]
    public async Task UploadPhoto_WhenTheRequestHasNoFile_ShouldReturnBadRequest()
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/me/photo") { Content = new MultipartFormDataContent() };
        request.WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadPhoto_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/me/photo") { Content = MultipartOf(SampleImages.Jpeg(), "photo.jpg", "image/jpeg") };

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UploadPhoto_WhenTheAccountWasNeverOpened_ShouldReturnNotFoundAndSendNothing()
    {
        var accountId = Guid.NewGuid();

        var response = await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
        Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldBeEmpty();
    }

    [Fact]
    public async Task UploadPhoto_WhenThereIsAPhoto_ShouldReplaceItAndDeleteThePreviousFile()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        var first = Files.FilesOf(accountId, FileFolders.ProfilePhotos).Single().Id;

        var response = await UploadAsync(accountId, SampleImages.Png(), "photo.png", "image/png");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var current = Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldHaveSingleItem();
        current.Id.ShouldNotBe(first);
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoFileId.ShouldBe(current.Id);
    }

    [Fact]
    public async Task UploadPhoto_WhenThePreviousFileCannotBeDeleted_ShouldQueueItAndTheRetryDeletesIt()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        var first = Files.FilesOf(accountId, FileFolders.ProfilePhotos).Single().Id;
        Files.DeleteFails = true;

        try
        {
            var response = await UploadAsync(accountId, SampleImages.Png(), "photo.png", "image/png");

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            Files.DeleteFails = false;
        }

        (await accountsApiFactory.ReadFileDeletionsAsync()).ShouldContain(fileDeletion => fileDeletion.FileId == first);
        Files.Files.ShouldContain(file => file.Id == first);

        await using var scope = accountsApiFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IFileDeletionService>().DeletePendingAsync(Cancellation);

        Files.Files.ShouldNotContain(file => file.Id == first);
        (await accountsApiFactory.ReadFileDeletionsAsync()).ShouldNotContain(fileDeletion => fileDeletion.FileId == first);
    }

    [Fact]
    public async Task GetMe_WhenFilesRefusesTheToken_ShouldStillAnswerWithoutThePhotoUrl()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        Files.RefusesToken = true;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);

            var response = await _httpClient.SendAsync(request, Cancellation);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.ReadJsonAsync()).GetProperty("photoUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        }
        finally
        {
            Files.RefusesToken = false;
        }
    }

    [Fact]
    public async Task UploadPhoto_WhenFilesIsDown_ShouldReturnServiceUnavailableAndKeepTheAccountAsItWas()
    {
        var accountId = await CreateAccountAsync();
        Files.IsUnavailable = true;

        try
        {
            var response = await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");

            await response.ShouldBeProblemAsync(HttpStatusCode.ServiceUnavailable);
            (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoFileId.ShouldBeNull();
        }
        finally
        {
            Files.IsUnavailable = false;
        }
    }

    [Fact]
    public async Task GetMe_WhenFilesIsDown_ShouldStillAnswerWithoutThePhotoUrl()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        Files.IsUnavailable = true;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);

            var response = await _httpClient.SendAsync(request, Cancellation);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await response.ReadJsonAsync()).GetProperty("photoUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        }
        finally
        {
            Files.IsUnavailable = false;
        }
    }

    [Fact]
    public async Task GetMe_WhenThereIsAPhoto_ShouldReturnTheSignedUrlOfFiles()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        var photoUrl = (await response.ReadJsonAsync()).GetProperty("photoUrl").GetString().ShouldNotBeNull();
        photoUrl.ShouldContain($"/{FileFolders.ProfilePhotos}/");
        photoUrl.ShouldContain("sig=");
    }

    [Fact]
    public async Task DeletePhoto_ShouldDeleteTheFileAndClearTheUrl()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me/photo").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadJsonAsync()).GetProperty("photoUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldBeEmpty();
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoFileId.ShouldBeNull();
    }

    [Fact]
    public async Task DeletePhoto_WhenFilesIsDown_ShouldReturnServiceUnavailableAndKeepThePhoto()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        Files.IsUnavailable = true;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me/photo").WithAccount(accountId);

            var response = await _httpClient.SendAsync(request, Cancellation);

            await response.ShouldBeProblemAsync(HttpStatusCode.ServiceUnavailable);
            (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoFileId.ShouldNotBeNull();
        }
        finally
        {
            Files.IsUnavailable = false;
        }
    }

    [Fact]
    public async Task DeleteMe_ShouldDeleteThePhotoAndTheScansToo()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        await Files.UploadAsync(FileFolders.DriverLicenses, accountId, "license.pdf", new MemoryStream(SampleImages.Pdf()), Cancellation);
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        Files.FilesOf(accountId, FileFolders.ProfilePhotos).ShouldBeEmpty();
        Files.FilesOf(accountId, FileFolders.DriverLicenses).ShouldBeEmpty();
        (await accountsApiFactory.ReadAccountAsync(accountId)).ShouldBeNull();
    }

    [Fact]
    public async Task DeleteMe_WhenFilesIsDown_ShouldReturnServiceUnavailableAndKeepTheAccount()
    {
        var accountId = await CreateAccountAsync();
        Files.IsUnavailable = true;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(accountId);

            var response = await _httpClient.SendAsync(request, Cancellation);

            await response.ShouldBeProblemAsync(HttpStatusCode.ServiceUnavailable);
            (await accountsApiFactory.ReadAccountAsync(accountId)).ShouldNotBeNull();
        }
        finally
        {
            Files.IsUnavailable = false;
        }
    }

    private async Task<Guid> CreateAccountAsync()
    {
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);
        (await _httpClient.SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        return accountId;
    }

    private async Task<HttpResponseMessage> UploadAsync(
        Guid accountId,
        byte[] bytes,
        string fileName,
        string contentType)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/v1/me/photo") { Content = MultipartOf(bytes, fileName, contentType) };
        request.WithAccount(accountId);
        return await _httpClient.SendAsync(request, Cancellation);
    }

    private static MultipartFormDataContent MultipartOf(
        byte[] bytes,
        string fileName,
        string contentType)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        return new MultipartFormDataContent { { file, "photo", fileName } };
    }
}
