using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Application.Services;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Domain.Enums;
using Rotamo.Rides.TestSupport.Fakes;
using Rotamo.Rides.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Rides.UnitTests.Services;

public sealed class PendingRideServiceTests
{
    private readonly FakeRideRepository _fakeRideRepository = new();
    private readonly FakeInbox _fakeInbox = new();
    private readonly FakeOutbox _fakeOutbox = new();
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero));
    private readonly PendingRideService _pendingRideService;

    public PendingRideServiceTests() =>
        _pendingRideService = new PendingRideService(
            _fakeRideRepository,
            _fakeInbox,
            _fakeOutbox,
            Microsoft.Extensions.Options.Options.Create(new PendingRideOptions()),
            _timeProvider);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartAsync_ShouldStartThePendingRideAndEnqueueRideStarted()
    {
        var ride = PendingRide();

        await _pendingRideService.StartAsync(Guid.NewGuid(), ride.Id, Cancellation);

        ride.Status.ShouldBe(RideStatus.InProgress);
        var (payload, subject, aggregateVersion) = _fakeOutbox.Enqueued.ShouldHaveSingleItem();
        payload.ShouldBeOfType<RideStarted>().RideId.ShouldBe(ride.Id);
        subject.ShouldBe(ride.Id.ToString());
        aggregateVersion.ShouldBe(ride.Version);
    }

    [Fact]
    public async Task StartAsync_WhenTheMessageWasAlreadyHandled_ShouldChangeNothing()
    {
        var ride = PendingRide();
        var messageId = Guid.NewGuid();
        await _pendingRideService.StartAsync(messageId, ride.Id, Cancellation);
        var version = ride.Version;

        await _pendingRideService.StartAsync(messageId, ride.Id, Cancellation);

        ride.Version.ShouldBe(version);
        _fakeOutbox.Enqueued.Count.ShouldBe(1);
    }

    [Fact]
    public async Task StartAsync_WhenTheRideAlreadyFailed_ShouldIgnoreTheMessage()
    {
        var ride = PendingRide();
        ride.Fail("The vehicle was not unlocked in time", _timeProvider);

        await _pendingRideService.StartAsync(Guid.NewGuid(), ride.Id, Cancellation);

        ride.Status.ShouldBe(RideStatus.Failed);
        _fakeOutbox.Enqueued.ShouldBeEmpty();
    }

    [Fact]
    public async Task StartAsync_WhenTheRideDoesNotExist_ShouldIgnoreTheMessage()
    {
        await _pendingRideService.StartAsync(Guid.NewGuid(), Guid.NewGuid(), Cancellation);

        _fakeOutbox.Enqueued.ShouldBeEmpty();
    }

    [Fact]
    public async Task FailAsync_ShouldFailThePendingRideAndEnqueueRideFailed()
    {
        var ride = PendingRide();

        await _pendingRideService.FailAsync(Guid.NewGuid(), ride.Id, "No signal", Cancellation);

        ride.Status.ShouldBe(RideStatus.Failed);
        ride.FailureReason.ShouldBe("No signal");
        var (payload, _, aggregateVersion) = _fakeOutbox.Enqueued.ShouldHaveSingleItem();
        var rideFailed = payload.ShouldBeOfType<RideFailed>();
        rideFailed.RideId.ShouldBe(ride.Id);
        rideFailed.Reason.ShouldBe("No signal");
        aggregateVersion.ShouldBe(2);
    }

    [Fact]
    public async Task FailAsync_WhenTheRideIsInProgress_ShouldIgnoreTheMessage()
    {
        var ride = PendingRide();
        ride.Start(_timeProvider);

        await _pendingRideService.FailAsync(Guid.NewGuid(), ride.Id, "No signal", Cancellation);

        ride.Status.ShouldBe(RideStatus.InProgress);
        _fakeOutbox.Enqueued.ShouldBeEmpty();
    }

    private Ride PendingRide()
    {
        var ride = Ride.Request(Guid.NewGuid(), Guid.NewGuid());
        _fakeRideRepository.Stored.Add(ride);

        return ride;
    }
}
