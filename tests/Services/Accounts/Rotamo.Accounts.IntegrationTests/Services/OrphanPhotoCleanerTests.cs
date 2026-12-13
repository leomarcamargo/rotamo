using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Accounts.Application.Services.Abstractions;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Infrastructure.Core.Storages;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Services;

[Collection(AccountsApiDefinition.Name)]
public sealed class OrphanPhotoCleanerTests(AccountsApiFactory accountsApiFactory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CleanAsync_ShouldDeleteTheBlobNoAccountPointsAtAndKeepThePhotoOfAnAccount()
    {
        var storageProvider = accountsApiFactory.Services.GetRequiredService<IStorageProvider>();
        var accountId = Guid.NewGuid();
        var kept = await UploadThroughTheApiAsync(accountId);
        var orphan = $"{Guid.NewGuid()}/{Guid.CreateVersion7()}.jpg";
        await using (var content = new MemoryStream(SampleImages.Jpeg()))
        {
            await storageProvider.UploadAsync("profile-photos", orphan, content, "image/jpeg", Cancellation);
        }

        // The grace period of this host is one second, and the storage clock has a resolution of one second.
        await Task.Delay(TimeSpan.FromSeconds(1.5), Cancellation);
        await using var scope = accountsApiFactory.Services.CreateAsyncScope();
        var deleted = await scope.ServiceProvider.GetRequiredService<IOrphanPhotoCleaner>().CleanAsync(Cancellation);

        deleted.ShouldBeGreaterThanOrEqualTo(1);
        var names = (await storageProvider.ListAsync("profile-photos", Cancellation)).Select(stored => stored.Name).ToList();
        names.ShouldNotContain(orphan);
        names.ShouldContain(kept);
    }

    private async Task<string> UploadThroughTheApiAsync(Guid accountId)
    {
        using var httpClient = accountsApiFactory.CreateClient();
        using var open = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);
        (await httpClient.SendAsync(open, Cancellation)).EnsureSuccessStatusCode();

        var file = new ByteArrayContent(SampleImages.Jpeg());
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        using var upload = new HttpRequestMessage(HttpMethod.Put, "/api/v1/me/photo")
        {
            Content = new MultipartFormDataContent { { file, "photo", "photo.jpg" } },
        };
        upload.WithAccount(accountId);
        (await httpClient.SendAsync(upload, Cancellation)).EnsureSuccessStatusCode();

        var account = await accountsApiFactory.ReadAccountAsync(accountId);
        return account!.PhotoBlobName!;
    }
}
