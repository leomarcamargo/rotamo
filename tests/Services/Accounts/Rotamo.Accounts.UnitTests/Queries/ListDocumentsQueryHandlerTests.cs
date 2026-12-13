using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Queries.ListDocuments;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Queries;

public sealed class ListDocumentsQueryHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeDocumentRepository _fakeDocumentRepository = new();
    private readonly FakeFilesClient _fakeFilesClient = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));
    private readonly ListDocumentsQueryHandler _listDocumentsQueryHandler;
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");

    public ListDocumentsQueryHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        var accountFileService = new AccountFileService(_fakeFilesClient, NullLogger<AccountFileService>.Instance);

        _listDocumentsQueryHandler = new ListDocumentsQueryHandler(
            _fakeAccountRepository,
            _fakeDocumentRepository,
            accountFileService);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private Document StoredLicense(
        DateOnly expiresOn,
        Guid? fileId = null)
    {
        var document = Document.SubmitDriverLicense(_account.Id, "12345678901", "B", expiresOn, fileId, _timeProvider);
        _fakeDocumentRepository.Stored.Add(document);
        _timeProvider.Advance(TimeSpan.FromMinutes(1));
        return document;
    }

    private async Task<Guid> StoredScanAsync() =>
        (await _fakeFilesClient.UploadAsync(
            FileFolders.DriverLicenses,
            _account.Id,
            "license.pdf",
            new MemoryStream(SampleImages.Pdf()),
            Cancellation)).Id;

    [Fact]
    public async Task Handle_ShouldListTheMostRecentFirstWithTheNumberMasked()
    {
        var older = StoredLicense(new DateOnly(2030, 1, 31));
        var newer = StoredLicense(new DateOnly(2031, 1, 31));

        var result = await _listDocumentsQueryHandler.Handle(new ListDocumentsQuery(_account.Id), Cancellation);

        result.Select(document => document.Id).ShouldBe([newer.Id, older.Id]);
        result.ShouldAllBe(document => document.MaskedNumber == "********901");
    }

    [Fact]
    public async Task Handle_ShouldReturnTheParametersOfEachDocument()
    {
        StoredLicense(new DateOnly(2030, 1, 31));

        var result = await _listDocumentsQueryHandler.Handle(new ListDocumentsQuery(_account.Id), Cancellation);

        result.ShouldHaveSingleItem().Parameters["DriverLicenseCategory"].ShouldBe("B");
    }

    [Fact]
    public async Task Handle_WhenThereIsAScan_ShouldSignItsUrl()
    {
        StoredLicense(new DateOnly(2030, 1, 31), await StoredScanAsync());

        var result = await _listDocumentsQueryHandler.Handle(new ListDocumentsQuery(_account.Id), Cancellation);

        var document = result.ShouldHaveSingleItem();
        document.HasScan.ShouldBeTrue();
        document.ScanUrl.ShouldNotBeNull();
    }

    [Fact]
    public async Task Handle_WhenFilesIsDown_ShouldStillListTheDocumentsWithoutTheScanUrl()
    {
        StoredLicense(new DateOnly(2030, 1, 31), await StoredScanAsync());
        _fakeFilesClient.IsUnavailable = true;

        var result = await _listDocumentsQueryHandler.Handle(new ListDocumentsQuery(_account.Id), Cancellation);

        var document = result.ShouldHaveSingleItem();
        document.HasScan.ShouldBeTrue();
        document.ScanUrl.ShouldBeNull();
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound() =>
        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _listDocumentsQueryHandler.Handle(new ListDocumentsQuery(Guid.CreateVersion7()), Cancellation));
}
