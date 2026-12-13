using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Infrastructure.Core.Storages;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

[Collection(AccountsApiDefinition.Name)]
public sealed class PhotoEndpointTests(AccountsApiFactory accountsApiFactory)
{
    private readonly HttpClient _httpClient = accountsApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("jpg", "image/jpeg")]
    [InlineData("png", "image/png")]
    [InlineData("webp", "image/webp")]
    public async Task UploadPhoto_WhenTheFileIsAnImage_ShouldStoreItAndReturnAReadableUrl(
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
        var photoUrl = (await response.ReadJsonAsync()).GetProperty("photoUrl").GetString().ShouldNotBeNull();
        (await BlobNamesOfAsync(accountId)).ShouldHaveSingleItem().ShouldEndWith($".{extension}");

        // The short-lived URL is the only way to read the photo: the container is private.
        var downloaded = await new HttpClient().GetAsync(photoUrl, Cancellation);
        downloaded.StatusCode.ShouldBe(HttpStatusCode.OK);
        downloaded.Content.Headers.ContentType!.MediaType.ShouldBe(contentType);
        (await downloaded.Content.ReadAsByteArrayAsync(Cancellation)).ShouldBe(bytes);
    }

    [Fact]
    public async Task UploadPhoto_WhenTheContainerIsPrivate_ShouldRefuseTheBlobWithoutTheSignature()
    {
        var accountId = await CreateAccountAsync();
        var response = await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        var photoUrl = new Uri((await response.ReadJsonAsync()).GetProperty("photoUrl").GetString()!);

        var withoutSignature = new Uri(photoUrl.GetLeftPart(UriPartial.Path));
        var anonymous = await new HttpClient().GetAsync(withoutSignature, Cancellation);

        anonymous.StatusCode.ShouldNotBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task UploadPhoto_WhenAnExecutableIsNamedAsAJpeg_ShouldReturnBadRequestAndStoreNothing()
    {
        var accountId = await CreateAccountAsync();

        var response = await UploadAsync(accountId, SampleImages.Executable(), "photo.jpg", "image/jpeg");

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("photo", out _).ShouldBeTrue();
        (await BlobNamesOfAsync(accountId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task UploadPhoto_WhenTheFileIsAGifSentAsPng_ShouldReturnBadRequest()
    {
        var accountId = await CreateAccountAsync();

        var response = await UploadAsync(accountId, SampleImages.Gif(), "photo.png", "image/png");

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UploadPhoto_WhenTheFileHasExactlyTwoMegabytes_ShouldStoreIt()
    {
        var accountId = await CreateAccountAsync();

        var response = await UploadAsync(accountId, SampleImages.Jpeg(PhotoOptions.MaximumAllowedBytes), "photo.jpg", "image/jpeg");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await BlobNamesOfAsync(accountId)).ShouldHaveSingleItem();
    }

    [Fact]
    public async Task UploadPhoto_WhenTheFileIsOneByteOverTwoMegabytes_ShouldReturnBadRequestAndStoreNothing()
    {
        var accountId = await CreateAccountAsync();

        var response = await UploadAsync(accountId, SampleImages.Jpeg(PhotoOptions.MaximumAllowedBytes + 1), "photo.jpg", "image/jpeg");

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("length", out _).ShouldBeTrue();
        (await BlobNamesOfAsync(accountId)).ShouldBeEmpty();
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
    public async Task UploadPhoto_WhenTheAccountWasNeverOpened_ShouldReturnNotFoundAndStoreNothing()
    {
        var accountId = Guid.NewGuid();

        var response = await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
        (await BlobNamesOfAsync(accountId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task UploadPhoto_WhenThereIsAPhoto_ShouldReplaceItAndDeleteThePreviousVersion()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        var first = (await BlobNamesOfAsync(accountId)).Single();

        var response = await UploadAsync(accountId, SampleImages.Png(), "photo.png", "image/png");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var names = await BlobNamesOfAsync(accountId);
        names.ShouldHaveSingleItem().ShouldNotBe(first);
        names.Single().ShouldEndWith(".png");
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoBlobName.ShouldBe(names.Single());
    }

    [Fact]
    public async Task DeletePhoto_ShouldRemoveTheBlobAndTheUrl()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me/photo").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadJsonAsync()).GetProperty("photoUrl").ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        (await BlobNamesOfAsync(accountId)).ShouldBeEmpty();
        (await accountsApiFactory.ReadAccountAsync(accountId))!.PhotoBlobName.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteMe_ShouldDeleteThePhotoToo()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await BlobNamesOfAsync(accountId)).ShouldBeEmpty();
    }

    [Fact]
    public async Task GetMe_WhenThereIsAPhoto_ShouldReturnAFreshUrlEachTime()
    {
        var accountId = await CreateAccountAsync();
        await UploadAsync(accountId, SampleImages.Jpeg(), "photo.jpg", "image/jpeg");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        var photoUrl = (await response.ReadJsonAsync()).GetProperty("photoUrl").GetString().ShouldNotBeNull();
        photoUrl.ShouldContain("/profile-photos/");
        photoUrl.ShouldContain("sig=");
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

    private async Task<IReadOnlyList<string>> BlobNamesOfAsync(Guid accountId)
    {
        var storageProvider = accountsApiFactory.Services.GetRequiredService<IStorageProvider>();
        var objects = await storageProvider.ListAsync("profile-photos", Cancellation);
        return [.. objects.Select(stored => stored.Name).Where(name => name.StartsWith($"{accountId}/", StringComparison.Ordinal))];
    }
}
