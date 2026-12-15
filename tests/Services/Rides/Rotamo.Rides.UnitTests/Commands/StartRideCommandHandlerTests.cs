using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Rotamo.Contracts.Events.Rides;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Commands.StartRide;
using Rotamo.Rides.Application.Locking;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Application.Services;
using Rotamo.Rides.Domain.Enums;
using Rotamo.Rides.TestSupport.Fakes;
using Rotamo.Rides.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Rides.UnitTests.Commands;

public sealed class StartRideCommandHandlerTests
{
    private readonly FakeRideRepository _fakeRideRepository = new();
    private readonly FakeOutbox _fakeOutbox = new();
    private readonly FakeVehicleReleaseService _fakeVehicleReleaseService = new();
    private readonly FakeAccountsClient _fakeAccountsClient = new();
    private readonly FakeFleetClient _fakeFleetClient = new();
    private readonly StartRideCommandHandler _startRideCommandHandler;
    private readonly StartRideCommand _command = new(Guid.CreateVersion7(), Guid.CreateVersion7());

    public StartRideCommandHandlerTests()
    {
        var rideStartLock = new RideStartLock(
            new FakeDistributedLockProvider(),
            Microsoft.Extensions.Options.Options.Create(new RideLockOptions()),
            new LockReleaseService(NullLogger<LockReleaseService>.Instance),
            NullLogger<RideStartLock>.Instance);

        _startRideCommandHandler = new StartRideCommandHandler(
            _fakeRideRepository,
            _fakeAccountsClient,
            _fakeFleetClient,
            rideStartLock,
            _fakeOutbox,
            TimeProvider.System,
            _fakeVehicleReleaseService);
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Handle_ShouldStoreAPendingRideWithoutReleasingTheVehicle()
    {
        var ride = await _startRideCommandHandler.Handle(_command, Cancellation);

        ride.Status.ShouldBe(RideStatus.Pending);
        _fakeVehicleReleaseService.Releases.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldEnqueueRideRequestedWithTheVersionOfTheRide()
    {
        var ride = await _startRideCommandHandler.Handle(_command, Cancellation);

        var (payload, subject, aggregateVersion) = _fakeOutbox.Enqueued.ShouldHaveSingleItem();
        var rideRequested = payload.ShouldBeOfType<RideRequested>();
        rideRequested.RideId.ShouldBe(ride.Id);
        rideRequested.AccountId.ShouldBe(_command.AccountId);
        rideRequested.VehicleId.ShouldBe(_command.VehicleId);
        subject.ShouldBe(ride.Id.ToString());
        aggregateVersion.ShouldBe(1);
    }

    [Fact]
    public async Task Handle_ShouldNotConfirmTheReservation()
    {
        await _startRideCommandHandler.Handle(_command, Cancellation);

        // Fleet confirms it when it unlocks the vehicle.
        _fakeFleetClient.Confirmations.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_WhenTheAccountIsBlocked_ShouldRefuseWithoutReservingTheVehicle()
    {
        _fakeAccountsClient.Blocked = true;

        await Should.ThrowAsync<ForbiddenException>(() => _startRideCommandHandler.Handle(_command, Cancellation).AsTask());

        _fakeRideRepository.Stored.ShouldBeEmpty();
        _fakeFleetClient.Reservations.ShouldBe(0);
    }

    [Fact]
    public async Task Handle_WhenAccountsDoesNotAnswer_ShouldRefuseInsteadOfStartingTheRide()
    {
        _fakeAccountsClient.Failure = new DependencyUnavailableException("Accounts is down");

        await Should.ThrowAsync<DependencyUnavailableException>(() => _startRideCommandHandler.Handle(_command, Cancellation).AsTask());

        _fakeRideRepository.Stored.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenTheWriteIsRefused_ShouldReleaseTheVehicleAndRethrow()
    {
        _fakeRideRepository.AddFailure = new BusinessException("The vehicle already has a ride in progress");

        await Should.ThrowAsync<BusinessException>(() => _startRideCommandHandler.Handle(_command, Cancellation).AsTask());

        _fakeVehicleReleaseService.Releases.ShouldHaveSingleItem().VehicleId.ShouldBe(_command.VehicleId);
    }

    [Fact]
    public async Task Handle_WhenTheWriteFailsAndTheRideWasNotStored_ShouldReleaseTheVehicleAndRethrow()
    {
        _fakeRideRepository.AddFailure = new TimeoutException("The database did not answer");

        await Should.ThrowAsync<TimeoutException>(() => _startRideCommandHandler.Handle(_command, Cancellation).AsTask());

        _fakeVehicleReleaseService.Releases.ShouldHaveSingleItem().VehicleId.ShouldBe(_command.VehicleId);
    }

    [Fact]
    public async Task Handle_WhenTheWriteFailsAfterTheCommit_ShouldKeepTheVehicleAndReturnTheRide()
    {
        // The commit reached the database, but the caller saw a timeout or a cancellation.
        _fakeRideRepository.AddFailure = new OperationCanceledException();
        _fakeRideRepository.StoredDespiteFailure = true;

        var ride = await _startRideCommandHandler.Handle(_command, Cancellation);

        ride.Status.ShouldBe(RideStatus.Pending);
        _fakeVehicleReleaseService.Releases.ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_WhenNobodyCanTellIfTheRideWasStored_ShouldNotReleaseTheVehicle()
    {
        _fakeRideRepository.AddFailure = new TimeoutException("The database did not answer");
        _fakeRideRepository.ExistsFailure = new InvalidOperationException("The database is unreachable");

        await Should.ThrowAsync<InvalidOperationException>(() => _startRideCommandHandler.Handle(_command, Cancellation).AsTask());

        _fakeVehicleReleaseService.Releases.ShouldBeEmpty();
    }
}
