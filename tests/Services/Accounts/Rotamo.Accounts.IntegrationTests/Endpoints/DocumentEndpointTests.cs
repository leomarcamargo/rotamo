using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Domain.Constants;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.IntegrationTests.Extensions;
using Rotamo.Accounts.IntegrationTests.Fixtures;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Shouldly;

namespace Rotamo.Accounts.IntegrationTests.Endpoints;

[Collection(AccountsApiDefinition.Name)]
public sealed class DocumentEndpointTests(AccountsApiFactory accountsApiFactory)
{
    private const string LicenseRoute = "/api/v1/me/documents/driver-license";

    private readonly HttpClient _httpClient = accountsApiFactory.CreateClient();

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private FakeFilesClient Files => accountsApiFactory.FilesHandler.Store;

    [Fact]
    public async Task SubmitDriverLicense_ShouldKeepTheLicenceAsAGenericDocumentAndMaskTheNumber()
    {
        var accountId = await CreateAccountAsync();

        var response = await SubmitAsync(accountId, "12345678901", "b", "2099-01-31");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("type").GetString().ShouldBe("DriverLicense");
        body.GetProperty("maskedNumber").GetString().ShouldBe("********901");
        body.GetProperty("parameters").GetProperty(DocumentParameterNames.DriverLicenseCategory).GetString().ShouldBe("B");
        body.GetProperty("parameters").GetProperty(DocumentParameterNames.DriverLicenseExpirationDate).GetString().ShouldBe("2099-01-31");
        body.GetProperty("isCurrent").GetBoolean().ShouldBeTrue();
        body.GetProperty("hasScan").GetBoolean().ShouldBeFalse();

        var stored = (await accountsApiFactory.ReadDocumentsAsync(accountId)).ShouldHaveSingleItem();
        stored.Number.ShouldBe("12345678901");
        stored.Type.ShouldBe(DocumentType.DriverLicense);
        stored.Parameters.Select(parameter => parameter.Key).Order()
            .ShouldBe([DocumentParameterNames.DriverLicenseCategory, DocumentParameterNames.DriverLicenseExpirationDate]);
    }

    [Fact]
    public async Task SubmitDriverLicense_WhenThereIsAScan_ShouldKeepOnlyItsIdAndReturnItsUrl()
    {
        var accountId = await CreateAccountAsync();

        var response = await SubmitAsync(accountId, "12345678901", "B", "2099-01-31", SampleImages.Pdf(300), "license.pdf");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await response.ReadJsonAsync();
        body.GetProperty("hasScan").GetBoolean().ShouldBeTrue();
        body.GetProperty("scanUrl").GetString().ShouldNotBeNull().ShouldContain(FileFolders.DriverLicenses);

        var file = Files.FilesOf(accountId, FileFolders.DriverLicenses).ShouldHaveSingleItem();
        file.Confirmed.ShouldBeTrue();
        (await accountsApiFactory.ReadDocumentsAsync(accountId)).Single().FileId.ShouldBe(file.Id);
    }

    [Fact]
    public async Task SubmitDriverLicense_WhenItIsRenewed_ShouldKeepThePreviousDocumentAsHistory()
    {
        var accountId = await CreateAccountAsync();
        await SubmitAsync(accountId, "12345678901", "B", "2099-01-31");

        var response = await SubmitAsync(accountId, "12345678901", "AB", "2100-01-31");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var documents = await accountsApiFactory.ReadDocumentsAsync(accountId);
        documents.Count.ShouldBe(2);
        documents.Count(document => document.IsCurrent).ShouldBe(1);
        documents.Single(document => document.IsCurrent).ParameterValue(DocumentParameterNames.DriverLicenseCategory).ShouldBe("AB");
        documents.Single(document => !document.IsCurrent).ParameterValue(DocumentParameterNames.DriverLicenseCategory).ShouldBe("B");
    }

    [Theory]
    [InlineData("1234", "B", "2099-01-31")]
    [InlineData("12345678901", "Z", "2099-01-31")]
    [InlineData("12345678901", "B", "2000-01-31")]
    public async Task SubmitDriverLicense_WhenTheLicenceIsNotAcceptable_ShouldReturnConflictAndKeepTheCurrentOne(
        string number,
        string category,
        string expiresOn)
    {
        var accountId = await CreateAccountAsync();
        await SubmitAsync(accountId, "12345678901", "B", "2099-01-31");

        var response = await SubmitAsync(accountId, number, category, expiresOn, SampleImages.Pdf(), "license.pdf");

        await response.ShouldBeProblemAsync(HttpStatusCode.Conflict);
        var document = (await accountsApiFactory.ReadDocumentsAsync(accountId)).ShouldHaveSingleItem();
        document.IsCurrent.ShouldBeTrue();
        Files.FilesOf(accountId, FileFolders.DriverLicenses).ShouldBeEmpty();
    }

    [Fact]
    public async Task SubmitDriverLicense_WhenTheScanIsNotAnAcceptedFile_ShouldReturnBadRequestAndSaveNothing()
    {
        var accountId = await CreateAccountAsync();

        var response = await SubmitAsync(accountId, "12345678901", "B", "2099-01-31", SampleImages.Executable(), "license.pdf");

        await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        (await accountsApiFactory.ReadDocumentsAsync(accountId)).ShouldBeEmpty();
        Files.FilesOf(accountId, FileFolders.DriverLicenses).ShouldBeEmpty();
    }

    [Fact]
    public async Task SubmitDriverLicense_WhenTheNumberIsMissing_ShouldReturnBadRequest()
    {
        var accountId = await CreateAccountAsync();

        var response = await SubmitAsync(accountId, " ", "B", "2099-01-31");

        var problem = await response.ShouldBeProblemAsync(HttpStatusCode.BadRequest);
        problem.GetProperty("errors").TryGetProperty("number", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task SubmitDriverLicense_WhenFilesIsDownAndThereIsAScan_ShouldReturnServiceUnavailableAndSaveNothing()
    {
        var accountId = await CreateAccountAsync();
        Files.IsUnavailable = true;

        try
        {
            var response = await SubmitAsync(accountId, "12345678901", "B", "2099-01-31", SampleImages.Pdf(), "license.pdf");

            await response.ShouldBeProblemAsync(HttpStatusCode.ServiceUnavailable);
            (await accountsApiFactory.ReadDocumentsAsync(accountId)).ShouldBeEmpty();
        }
        finally
        {
            Files.IsUnavailable = false;
        }
    }

    [Fact]
    public async Task SubmitDriverLicense_WhenThereIsNoToken_ShouldReturnUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, LicenseRoute) { Content = FormOf("12345678901", "B", "2099-01-31") };

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task SubmitDriverLicense_WhenTheAccountWasNeverOpened_ShouldReturnNotFound()
    {
        var response = await SubmitAsync(Guid.NewGuid(), "12345678901", "B", "2099-01-31");

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task ListDocuments_ShouldReturnTheCurrentOneAndTheHistoryMostRecentFirst()
    {
        var accountId = await CreateAccountAsync();
        await SubmitAsync(accountId, "12345678901", "B", "2099-01-31");
        await SubmitAsync(accountId, "12345678901", "AB", "2100-01-31");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me/documents").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var documents = (await response.ReadJsonAsync()).EnumerateArray().ToList();
        documents.Select(document => document.GetProperty("parameters").GetProperty(DocumentParameterNames.DriverLicenseCategory).GetString()).ShouldBe(["AB", "B"]);
        documents.Select(document => document.GetProperty("isCurrent").GetBoolean()).ShouldBe([true, false]);
    }

    [Fact]
    public async Task ListDocuments_WhenFilesIsDown_ShouldStillAnswerWithoutTheScanUrl()
    {
        var accountId = await CreateAccountAsync();
        await SubmitAsync(accountId, "12345678901", "B", "2099-01-31", SampleImages.Pdf(), "license.pdf");
        Files.IsUnavailable = true;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me/documents").WithAccount(accountId);

            var response = await _httpClient.SendAsync(request, Cancellation);

            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            var document = (await response.ReadJsonAsync()).EnumerateArray().Single();
            document.GetProperty("hasScan").GetBoolean().ShouldBeTrue();
            document.GetProperty("scanUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        }
        finally
        {
            Files.IsUnavailable = false;
        }
    }

    [Fact]
    public async Task ListDocumentsAsOperator_ShouldReturnTheDocumentsOfTheAccount()
    {
        var accountId = await CreateAccountAsync();
        await SubmitAsync(accountId, "12345678901", "B", "2099-01-31");
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/documents").WithOperator();

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.ReadJsonAsync()).EnumerateArray().ShouldHaveSingleItem();
    }

    [Fact]
    public async Task ListDocumentsAsOperator_WhenTheCallerIsAnAccount_ShouldReturnForbidden()
    {
        var accountId = await CreateAccountAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{accountId}/documents").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ListDocumentsAsOperator_WhenTheAccountDoesNotExist_ShouldReturnNotFound()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/accounts/{Guid.NewGuid()}/documents").WithOperator();

        var response = await _httpClient.SendAsync(request, Cancellation);

        await response.ShouldBeProblemAsync(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteMe_ShouldRemoveTheDocumentsOfTheAccount()
    {
        var accountId = await CreateAccountAsync();
        await SubmitAsync(accountId, "12345678901", "B", "2099-01-31", SampleImages.Pdf(), "license.pdf");
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await accountsApiFactory.ReadDocumentsAsync(accountId)).ShouldBeEmpty();
        Files.FilesOf(accountId, FileFolders.DriverLicenses).ShouldBeEmpty();
    }

    [Fact]
    public async Task DeleteMe_ShouldKeepTheStatusHistoryOfTheAccount()
    {
        var accountId = await CreateAccountAsync();
        await BlockAndUnblockAsync(accountId);
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/v1/me").WithAccount(accountId);

        var response = await _httpClient.SendAsync(request, Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await accountsApiFactory.ReadAccountAsync(accountId)).ShouldBeNull();
        (await accountsApiFactory.ReadStatusChangesAsync(accountId)).Count.ShouldBe(2);
    }

    private async Task BlockAndUnblockAsync(Guid accountId)
    {
        using var block = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/accounts/{accountId}/block")
        {
            Content = JsonContent.Create(new { reason = "Unpaid fines" }),
        }.WithOperator();
        (await _httpClient.SendAsync(block, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);

        using var unblock = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/accounts/{accountId}/unblock").WithOperator();
        (await _httpClient.SendAsync(unblock, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<Guid> CreateAccountAsync()
    {
        var accountId = Guid.NewGuid();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/me").WithAccount(accountId);
        (await _httpClient.SendAsync(request, Cancellation)).StatusCode.ShouldBe(HttpStatusCode.OK);
        return accountId;
    }

    private async Task<HttpResponseMessage> SubmitAsync(
        Guid accountId,
        string number,
        string category,
        string expiresOn,
        byte[]? scan = null,
        string? scanName = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, LicenseRoute)
        {
            Content = FormOf(number, category, expiresOn, scan, scanName),
        }.WithAccount(accountId);

        return await _httpClient.SendAsync(request, Cancellation);
    }

    private static MultipartFormDataContent FormOf(
        string number,
        string category,
        string expiresOn,
        byte[]? scan = null,
        string? scanName = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(number), "number" },
            { new StringContent(category), "category" },
            { new StringContent(expiresOn), "expiresOn" },
        };

        if (scan is not null)
        {
            var file = new ByteArrayContent(scan);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            form.Add(file, "scan", scanName ?? "scan");
        }

        return form;
    }
}
