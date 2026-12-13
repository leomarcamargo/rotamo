using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Files.Domain.Entities;
using Rotamo.Files.Domain.Enums;
using Shouldly;

namespace Rotamo.Files.UnitTests.Entities;

public sealed class StoredFileTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan _lifetime = TimeSpan.FromHours(1);

    private readonly FakeTimeProvider _fakeTimeProvider = new(_now);

    [Fact]
    public void Upload_ShouldCreateAPendingFileThatExpires()
    {
        var ownerId = Guid.CreateVersion7();

        var storedFile = NewFile(ownerId);

        storedFile.Status.ShouldBe(FileStatus.Pending);
        storedFile.ExpiresAt.ShouldBe(_now + _lifetime);
        storedFile.BlobName.ShouldBe($"{ownerId:N}/{storedFile.Id:N}.png");
        storedFile.Folder.ShouldBe("profile-photos");
        storedFile.ConfirmedAt.ShouldBeNull();
    }

    [Fact]
    public void Upload_WhenTheOwnerIsEmpty_ShouldThrow() =>
        Should.Throw<ArgumentException>(() => NewFile(Guid.Empty));

    [Fact]
    public void Upload_WhenTheSizeIsZero_ShouldThrow() =>
        Should.Throw<ArgumentOutOfRangeException>(() => StoredFile.Upload(
            "profile-photos",
            "photo.png",
            "image/png",
            "png",
            0,
            new string('a', 64),
            Guid.CreateVersion7(),
            "rotamo-accounts",
            _now,
            _lifetime));

    [Fact]
    public void Confirm_ShouldMakeTheFileActiveAndStopItExpiring()
    {
        var storedFile = NewFile();
        _fakeTimeProvider.Advance(TimeSpan.FromMinutes(10));

        storedFile.Confirm(_fakeTimeProvider.GetUtcNow());

        storedFile.Status.ShouldBe(FileStatus.Active);
        storedFile.ExpiresAt.ShouldBeNull();
        storedFile.ConfirmedAt.ShouldBe(_now.AddMinutes(10));
    }

    [Fact]
    public void Confirm_WhenTheFileIsActive_ShouldChangeNothing()
    {
        var storedFile = NewFile();
        storedFile.Confirm(_now);

        storedFile.Confirm(_now.AddMinutes(5));

        storedFile.ConfirmedAt.ShouldBe(_now);
    }

    [Fact]
    public void Confirm_WhenTheTimeIsOver_ShouldThrowBusinessException()
    {
        var storedFile = NewFile();

        Should.Throw<BusinessException>(() => storedFile.Confirm(_now + _lifetime));
        storedFile.Status.ShouldBe(FileStatus.Pending);
    }

    [Fact]
    public void Confirm_WhenTheFileIsDeleted_ShouldThrowBusinessException()
    {
        var storedFile = NewFile();
        storedFile.MarkDeleted(_now);

        Should.Throw<BusinessException>(() => storedFile.Confirm(_now));
    }

    [Fact]
    public void MarkDeleted_ShouldRecordWhenAndStopTheExpiry()
    {
        var storedFile = NewFile();

        storedFile.MarkDeleted(_now.AddMinutes(1));

        storedFile.Status.ShouldBe(FileStatus.Deleted);
        storedFile.DeletedAt.ShouldBe(_now.AddMinutes(1));
        storedFile.ExpiresAt.ShouldBeNull();
    }

    [Fact]
    public void MarkDeleted_WhenTheFileIsAlreadyDeleted_ShouldKeepTheFirstDate()
    {
        var storedFile = NewFile();
        storedFile.MarkDeleted(_now);

        storedFile.MarkDeleted(_now.AddHours(1));

        storedFile.DeletedAt.ShouldBe(_now);
    }

    [Fact]
    public void IsExpired_ShouldBeTrueOnlyForAPendingFileWhoseTimeIsOver()
    {
        var pending = NewFile();
        var active = NewFile();
        active.Confirm(_now);

        pending.IsExpired(_now + _lifetime - TimeSpan.FromSeconds(1)).ShouldBeFalse();
        pending.IsExpired(_now + _lifetime).ShouldBeTrue();
        active.IsExpired(_now + _lifetime).ShouldBeFalse();
    }

    private static StoredFile NewFile(Guid? ownerId = null) =>
        StoredFile.Upload(
            "profile-photos",
            "photo.png",
            "image/png",
            "png",
            1024,
            new string('a', 64),
            ownerId ?? Guid.CreateVersion7(),
            "rotamo-accounts",
            _now,
            _lifetime);
}
