using System.Security.Cryptography;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Application.Commands.UploadFile;
using Rotamo.Files.Application.Dtos;
using Rotamo.Files.Application.Services;
using Rotamo.Files.Domain.Enums;
using Rotamo.Files.TestSupport.Options;
using Rotamo.Files.TestSupport.Samples;
using Rotamo.Files.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Files.UnitTests.Commands;

public sealed class UploadFileCommandHandlerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeStoredFileRepository _fakeStoredFileRepository = new();
    private readonly FakeStorageProvider _fakeStorageProvider = new();
    private readonly UploadFileCommandHandler _uploadFileCommandHandler;

    public UploadFileCommandHandlerTests()
    {
        var filesOptions = MsOptions.Create(TestFilesOptions.Create());

        _uploadFileCommandHandler = new UploadFileCommandHandler(
            new FolderPolicyService(filesOptions),
            new FileBlobService(_fakeStorageProvider, filesOptions),
            _fakeStoredFileRepository,
            filesOptions,
            new FakeTimeProvider(_now));
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldStoreAPendingFileAndItsBlob()
    {
        var ownerId = Guid.CreateVersion7();
        var bytes = SampleFiles.Png(200);

        var fileDto = await Upload(TestFilesOptions.ProfilePhotos, ownerId, "me.png", bytes);

        fileDto.Status.ShouldBe(FileStatus.Pending);
        fileDto.ContentType.ShouldBe("image/png");
        fileDto.Size.ShouldBe(200);
        fileDto.OwnerId.ShouldBe(ownerId);
        fileDto.UploadedBy.ShouldBe(TestFilesOptions.AccountsClient);
        fileDto.ExpiresAt.ShouldBe(_now.AddHours(1));
        fileDto.Sha256.ShouldBe(Convert.ToHexStringLower(SHA256.HashData(bytes)));

        var stored = _fakeStoredFileRepository.Stored.ShouldHaveSingleItem();
        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBe([stored.BlobName]);
        _fakeStorageProvider.ContentTypeOf(TestFilesOptions.ProfilePhotos, stored.BlobName).ShouldBe("image/png");
    }

    [Fact]
    public async Task Handle_WhenTheNameClaimsAnotherTypeThanTheBytes_ShouldKeepTheTypeOfTheBytes()
    {
        var fileDto = await Upload(TestFilesOptions.ProfilePhotos, Guid.CreateVersion7(), "photo.jpg", SampleFiles.Webp());

        fileDto.ContentType.ShouldBe("image/webp");
        _fakeStoredFileRepository.Stored.Single().BlobName.ShouldEndWith(".webp");
    }

    [Fact]
    public async Task Handle_WhenAnExecutableIsNamedLikeAPhoto_ShouldThrowValidationException()
    {
        await Should.ThrowAsync<ValidationException>(() =>
            Upload(TestFilesOptions.ProfilePhotos, Guid.CreateVersion7(), "photo.jpg", SampleFiles.Executable()));

        _fakeStoredFileRepository.Stored.ShouldBeEmpty();
        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenThePdfGoesToAFolderThatAcceptsOnlyImages_ShouldThrowValidationException() =>
        await Should.ThrowAsync<ValidationException>(() =>
            Upload(TestFilesOptions.ProfilePhotos, Guid.CreateVersion7(), "scan.pdf", SampleFiles.Pdf()));

    [Fact]
    public async Task Handle_WhenThePdfGoesToTheDriverLicenses_ShouldStoreIt()
    {
        var fileDto = await Upload(TestFilesOptions.DriverLicenses, Guid.CreateVersion7(), "cnh.pdf", SampleFiles.Pdf());

        fileDto.ContentType.ShouldBe("application/pdf");
    }

    [Fact]
    public async Task Handle_WhenTheFileIsOverTheLimitOfTheFolder_ShouldThrowValidationException()
    {
        var tooBig = SampleFiles.Jpeg((2 * 1024 * 1024) + 1);

        await Should.ThrowAsync<ValidationException>(() =>
            Upload(TestFilesOptions.ProfilePhotos, Guid.CreateVersion7(), "big.jpg", tooBig));

        _fakeStorageProvider.NamesIn(TestFilesOptions.ProfilePhotos).ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheFileIsEmpty_ShouldThrowValidationException() =>
        await Should.ThrowAsync<ValidationException>(() =>
            Upload(TestFilesOptions.ProfilePhotos, Guid.CreateVersion7(), "empty.png", []));

    [Fact]
    public async Task Handle_WhenTheClientMayNotWriteTheFolder_ShouldThrowForbiddenException()
    {
        await Should.ThrowAsync<ForbiddenException>(() =>
            Upload(TestFilesOptions.VehicleImages, Guid.CreateVersion7(), "car.png", SampleFiles.Png()));

        _fakeStoredFileRepository.Stored.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheFolderDoesNotExist_ShouldThrowValidationException() =>
        await Should.ThrowAsync<ValidationException>(() =>
            Upload("receipts", Guid.CreateVersion7(), "a.png", SampleFiles.Png()));

    [Fact]
    public async Task Handle_WhenTheNameHasADirectory_ShouldKeepOnlyTheFileName()
    {
        var fileDto = await Upload(TestFilesOptions.ProfilePhotos, Guid.CreateVersion7(), @"..\..\etc/passwd.png", SampleFiles.Png());

        fileDto.OriginalName.ShouldBe("passwd.png");
    }

    [Fact]
    public async Task Handle_WhenTheStorageIsDown_ShouldThrowDependencyUnavailableExceptionAndSaveNothing()
    {
        _fakeStorageProvider.FailUploads = true;

        await Should.ThrowAsync<DependencyUnavailableException>(() =>
            Upload(TestFilesOptions.ProfilePhotos, Guid.CreateVersion7(), "me.png", SampleFiles.Png()));

        _fakeStoredFileRepository.Stored.ShouldBeEmpty();
    }

    private async Task<FileDto> Upload(
        string folder,
        Guid ownerId,
        string fileName,
        byte[] bytes)
    {
        await using var content = new MemoryStream(bytes);
        var command = new UploadFileCommand(folder, ownerId, fileName, content, TestFilesOptions.AccountsClient);

        return await _uploadFileCommandHandler.Handle(command, Cancellation);
    }
}
