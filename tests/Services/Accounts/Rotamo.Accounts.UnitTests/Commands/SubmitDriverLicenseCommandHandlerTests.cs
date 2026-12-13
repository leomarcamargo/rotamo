using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Commands.SubmitDriverLicense;
using Rotamo.Accounts.Application.Constants;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Constants;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.Domain.Enums;
using Rotamo.Accounts.TestSupport.Fakes;
using Rotamo.Accounts.TestSupport.Images;
using Rotamo.Accounts.UnitTests.Fakes;
using Rotamo.Domain.Core.Exceptions;
using Shouldly;

namespace Rotamo.Accounts.UnitTests.Commands;

public sealed class SubmitDriverLicenseCommandHandlerTests
{
    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeDocumentRepository _fakeDocumentRepository = new();
    private readonly FakeFilesClient _fakeFilesClient = new();
    private readonly SubmitDriverLicenseCommandHandler _submitDriverLicenseCommandHandler;
    private readonly Account _account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");

    public SubmitDriverLicenseCommandHandlerTests()
    {
        _fakeAccountRepository.Stored.Add(_account);
        var accountFileService = new AccountFileService(_fakeFilesClient, NullLogger<AccountFileService>.Instance);

        _submitDriverLicenseCommandHandler = new SubmitDriverLicenseCommandHandler(
            _fakeAccountRepository,
            _fakeDocumentRepository,
            _fakeFilesClient,
            accountFileService,
            new FakeTimeProvider(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero)));
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private SubmitDriverLicenseCommand CommandFor(
        string number = "12345678901",
        byte[]? scan = null)
    {
        var content = scan is null ? null : new MemoryStream(scan);
        var length = scan?.Length ?? 0;
        var fileName = scan is null ? null : "license.pdf";

        return new SubmitDriverLicenseCommand(_account.Id, number, "B", new DateOnly(2030, 1, 31), content, length, fileName);
    }

    [Fact]
    public async Task Handle_ShouldKeepTheLicenceAsAGenericDocumentAndMaskTheNumber()
    {
        var result = await _submitDriverLicenseCommandHandler.Handle(CommandFor(), Cancellation);

        result.Type.ShouldBe(DocumentType.DriverLicense);
        result.MaskedNumber.ShouldBe("********901");
        result.Parameters[DocumentParameterNames.DriverLicenseCategory].ShouldBe("B");
        result.Parameters[DocumentParameterNames.DriverLicenseExpirationDate].ShouldBe("2030-01-31");
        result.HasScan.ShouldBeFalse();
        result.ScanUrl.ShouldBeNull();
        result.IsCurrent.ShouldBeTrue();
        _fakeDocumentRepository.Stored.ShouldHaveSingleItem().Number.ShouldBe("12345678901");
        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenThereIsAScan_ShouldStoreAndConfirmItAndReturnItsUrl()
    {
        var result = await _submitDriverLicenseCommandHandler.Handle(CommandFor(scan: SampleImages.Pdf()), Cancellation);

        result.HasScan.ShouldBeTrue();
        result.ScanUrl.ShouldNotBeNull();
        var file = _fakeFilesClient.FilesOf(_account.Id, FileFolders.DriverLicenses).ShouldHaveSingleItem();
        file.Confirmed.ShouldBeTrue();
        _fakeDocumentRepository.Stored.ShouldHaveSingleItem().FileId.ShouldBe(file.Id);
    }

    [Fact]
    public async Task Handle_WhenTheLicenceIsNotAcceptable_ShouldRefuseAndDeleteTheScan()
    {
        await Should.ThrowAsync<BusinessException>(
            async () => await _submitDriverLicenseCommandHandler.Handle(CommandFor(number: "123", scan: SampleImages.Pdf()), Cancellation));

        _fakeDocumentRepository.Stored.ShouldBeEmpty();
        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheLicenceIsNotAcceptable_ShouldRefuseBeforeSendingTheScan()
    {
        _fakeFilesClient.IsUnavailable = true;

        await Should.ThrowAsync<BusinessException>(
            async () => await _submitDriverLicenseCommandHandler.Handle(CommandFor(number: "123", scan: SampleImages.Pdf()), Cancellation));
    }

    [Fact]
    public async Task Handle_WhenTheScanIsNotAnAcceptedFile_ShouldRefuseAndSaveNothing()
    {
        await Should.ThrowAsync<ValidationException>(
            async () => await _submitDriverLicenseCommandHandler.Handle(CommandFor(scan: SampleImages.Executable()), Cancellation));

        _fakeDocumentRepository.Stored.ShouldBeEmpty();
        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheDocumentCannotBeSaved_ShouldDeleteTheScanAndRethrow()
    {
        _fakeDocumentRepository.AddFailure = new BusinessException("The documents of the account were changed by another request. Try again");

        await Should.ThrowAsync<BusinessException>(
            async () => await _submitDriverLicenseCommandHandler.Handle(CommandFor(scan: SampleImages.Pdf()), Cancellation));

        _fakeFilesClient.Files.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenFilesIsDownAndThereIsAScan_ShouldRefuseWithoutSavingTheDocument()
    {
        _fakeFilesClient.IsUnavailable = true;

        await Should.ThrowAsync<DependencyUnavailableException>(
            async () => await _submitDriverLicenseCommandHandler.Handle(CommandFor(scan: SampleImages.Pdf()), Cancellation));

        _fakeDocumentRepository.Stored.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenFilesIsDownAndThereIsNoScan_ShouldStillSaveTheDocument()
    {
        _fakeFilesClient.IsUnavailable = true;

        var result = await _submitDriverLicenseCommandHandler.Handle(CommandFor(), Cancellation);

        result.IsCurrent.ShouldBeTrue();
        _fakeDocumentRepository.Stored.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Handle_WhenTheAccountDoesNotExist_ShouldThrowNotFound()
    {
        var command = CommandFor() with { AccountId = Guid.CreateVersion7() };

        await Should.ThrowAsync<EntityNotFoundException>(
            async () => await _submitDriverLicenseCommandHandler.Handle(command, Cancellation));
    }
}
