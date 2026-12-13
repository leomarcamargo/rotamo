using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Accounts.Application.Options;
using Rotamo.Accounts.Application.Services;
using Rotamo.Accounts.Domain.Entities;
using Rotamo.Accounts.UnitTests.Fakes;
using Shouldly;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Rotamo.Accounts.UnitTests.Services;

public sealed class OrphanPhotoCleanerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    private readonly FakeAccountRepository _fakeAccountRepository = new();
    private readonly FakeStorageProvider _fakeStorageProvider = new();
    private readonly OrphanPhotoCleaner _orphanPhotoCleaner;

    public OrphanPhotoCleanerTests()
    {
        _orphanPhotoCleaner = new OrphanPhotoCleaner(
            _fakeAccountRepository,
            _fakeStorageProvider,
            MsOptions.Create(new PhotoOptions { OrphanGracePeriod = TimeSpan.FromHours(1) }),
            new FakeTimeProvider(_now),
            NullLogger<OrphanPhotoCleaner>.Instance);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CleanAsync_ShouldDeleteOnlyTheOldBlobsThatNoAccountPointsAt()
    {
        var account = Account.Register(Guid.CreateVersion7(), "Ana", "ana@demo.rotamo.local");
        var version = Guid.CreateVersion7();
        account.ReplacePhoto(version, "jpg");
        _fakeAccountRepository.Stored.Add(account);

        var referenced = account.PhotoBlobName!;
        var oldOrphan = $"{Guid.CreateVersion7()}/{Guid.CreateVersion7()}.png";
        var recentOrphan = $"{Guid.CreateVersion7()}/{Guid.CreateVersion7()}.png";
        _fakeStorageProvider.Add("profile-photos", referenced, _now.AddDays(-30));
        _fakeStorageProvider.Add("profile-photos", oldOrphan, _now.AddHours(-2));
        _fakeStorageProvider.Add("profile-photos", recentOrphan, _now.AddMinutes(-10));

        var deleted = await _orphanPhotoCleaner.CleanAsync(Cancellation);

        deleted.ShouldBe(1);
        _fakeStorageProvider.NamesIn("profile-photos").ShouldBe([referenced, recentOrphan], ignoreOrder: true);
    }

    [Fact]
    public async Task CleanAsync_WhenThereAreNoBlobs_ShouldDeleteNothing()
    {
        var deleted = await _orphanPhotoCleaner.CleanAsync(Cancellation);

        deleted.ShouldBe(0);
    }
}
