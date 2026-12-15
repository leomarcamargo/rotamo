using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Domain.Enums;
using Shouldly;

namespace Rotamo.Rides.UnitTests.Entities;

public sealed class RideTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero));

    public static TheoryData<RideStatus> NotPending => StatusesExcept(RideStatus.Pending);

    public static TheoryData<RideStatus> NotInProgress => StatusesExcept(RideStatus.InProgress);

    public static TheoryData<RideStatus> NotActive => StatusesExcept(
        RideStatus.Pending,
        RideStatus.InProgress);

    [Fact]
    public void Request_ShouldCreateAPendingRide()
    {
        var vehicleId = Guid.NewGuid();
        var accountId = Guid.NewGuid();

        var ride = Ride.Request(vehicleId, accountId);

        ride.Id.ShouldNotBe(Guid.Empty);
        ride.VehicleId.ShouldBe(vehicleId);
        ride.AccountId.ShouldBe(accountId);
        ride.Status.ShouldBe(RideStatus.Pending);
        ride.IsActive.ShouldBeTrue();
        ride.StartedAt.ShouldBeNull();
        ride.FinishedAt.ShouldBeNull();
    }

    [Fact]
    public void Request_ShouldStartAtVersionOne() => Ride.Request(Guid.NewGuid(), Guid.NewGuid()).Version.ShouldBe(1);

    [Fact]
    public void Request_WhenTheVehicleIsEmpty_ShouldThrow() => Should.Throw<ArgumentException>(() => Ride.Request(Guid.Empty, Guid.NewGuid()));

    [Fact]
    public void Request_WhenTheAccountIsEmpty_ShouldThrow() => Should.Throw<ArgumentException>(() => Ride.Request(Guid.NewGuid(), Guid.Empty));

    [Fact]
    public void Start_ShouldAdvanceTheVersion()
    {
        var ride = RideIn(RideStatus.Pending);

        ride.Start(_timeProvider);

        ride.Version.ShouldBe(2);
    }

    [Fact]
    public void Fail_ShouldAdvanceTheVersion()
    {
        var ride = RideIn(RideStatus.Pending);

        ride.Fail("No signal", _timeProvider);

        ride.Version.ShouldBe(2);
    }

    [Fact]
    public void Start_WhenPending_ShouldBeInProgress()
    {
        var ride = RideIn(RideStatus.Pending);

        ride.Start(_timeProvider);

        ride.Status.ShouldBe(RideStatus.InProgress);
        ride.StartedAt.ShouldBe(_timeProvider.GetUtcNow());
    }

    [Fact]
    public void Finish_WhenInProgress_ShouldRecordTheTelemetry()
    {
        var ride = RideIn(RideStatus.InProgress);

        ride.Finish(12.5m, 80, _timeProvider);

        ride.Status.ShouldBe(RideStatus.Finished);
        ride.OdometerKm.ShouldBe(12.5m);
        ride.EnergyPercent.ShouldBe(80);
        ride.FinishedAt.ShouldBe(_timeProvider.GetUtcNow());
        ride.IsActive.ShouldBeFalse();
    }

    [Theory]
    [InlineData(RideStatus.Pending)]
    [InlineData(RideStatus.InProgress)]
    public void Cancel_WhenActive_ShouldBeCancelled(RideStatus status)
    {
        var ride = RideIn(status);

        ride.Cancel(_timeProvider);

        ride.Status.ShouldBe(RideStatus.Cancelled);
        ride.FinishedAt.ShouldBe(_timeProvider.GetUtcNow());
        ride.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void Fail_WhenPending_ShouldRecordTheReason()
    {
        var ride = RideIn(RideStatus.Pending);

        ride.Fail("The vehicle could not be unlocked", _timeProvider);

        ride.Status.ShouldBe(RideStatus.Failed);
        ride.FailureReason.ShouldBe("The vehicle could not be unlocked");
        ride.FinishedAt.ShouldBe(_timeProvider.GetUtcNow());
        ride.IsActive.ShouldBeFalse();
    }

    [Theory]
    [MemberData(nameof(NotPending))]
    public void Start_WhenNotPending_ShouldBeRefused(RideStatus status)
    {
        var ride = RideIn(status);

        Should.Throw<BusinessException>(() => ride.Start(_timeProvider));
        ride.Status.ShouldBe(status);
    }

    [Theory]
    [MemberData(nameof(NotInProgress))]
    public void Finish_WhenNotInProgress_ShouldBeRefused(RideStatus status)
    {
        var ride = RideIn(status);

        Should.Throw<BusinessException>(() => ride.Finish(1, 1, _timeProvider));
        ride.Status.ShouldBe(status);
    }

    [Theory]
    [MemberData(nameof(NotActive))]
    public void Cancel_WhenNotActive_ShouldBeRefused(RideStatus status)
    {
        var ride = RideIn(status);

        Should.Throw<BusinessException>(() => ride.Cancel(_timeProvider));
        ride.Status.ShouldBe(status);
    }

    [Theory]
    [MemberData(nameof(NotPending))]
    public void Fail_WhenNotPending_ShouldBeRefused(RideStatus status)
    {
        var ride = RideIn(status);

        Should.Throw<BusinessException>(() => ride.Fail("Any reason", _timeProvider));
        ride.Status.ShouldBe(status);
    }

    [Fact]
    public void Finish_WhenTheOdometerIsNegative_ShouldThrow()
    {
        var ride = RideIn(RideStatus.InProgress);

        Should.Throw<ArgumentOutOfRangeException>(() => ride.Finish(-1, 1, _timeProvider));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Finish_WhenTheEnergyIsOutOfRange_ShouldThrow(int energyPercent)
    {
        var ride = RideIn(RideStatus.InProgress);

        Should.Throw<ArgumentOutOfRangeException>(() => ride.Finish(1, energyPercent, _timeProvider));
    }

    [Fact]
    public void Fail_WhenTheReasonIsBlank_ShouldThrow()
    {
        var ride = RideIn(RideStatus.Pending);

        Should.Throw<ArgumentException>(() => ride.Fail(" ", _timeProvider));
    }

    private static TheoryData<RideStatus> StatusesExcept(params RideStatus[] excluded) =>
        new(Enum.GetValues<RideStatus>().Where(status => !excluded.Contains(status)));

    // Walks the state machine to the wanted status, the way the use cases do.
    private Ride RideIn(RideStatus status)
    {
        var ride = Ride.Request(Guid.NewGuid(), Guid.NewGuid());

        switch (status)
        {
            case RideStatus.InProgress:
                ride.Start(_timeProvider);
                break;
            case RideStatus.Finished:
                ride.Start(_timeProvider);
                ride.Finish(1, 1, _timeProvider);
                break;
            case RideStatus.Cancelled:
                ride.Cancel(_timeProvider);
                break;
            case RideStatus.Failed:
                ride.Fail("Any reason", _timeProvider);
                break;
        }

        return ride;
    }
}
