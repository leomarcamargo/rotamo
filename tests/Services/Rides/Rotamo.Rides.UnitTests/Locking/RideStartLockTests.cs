using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Application.Locking;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.Application.Services;
using Rotamo.Rides.TestSupport.Fakes;
using Rotamo.Rides.UnitTests.Fakes;
using Shouldly;

namespace Rotamo.Rides.UnitTests.Locking;

public sealed class RideStartLockTests
{
    private readonly FakeDistributedLockProvider _fakeDistributedLockProvider = new();
    private readonly RideStartLock _rideStartLock;
    private readonly Guid _vehicleId = Guid.CreateVersion7();
    private readonly Guid _accountId = Guid.CreateVersion7();

    public RideStartLockTests() =>
        _rideStartLock = new RideStartLock(
            _fakeDistributedLockProvider,
            Microsoft.Extensions.Options.Options.Create(new RideLockOptions()),
            new LockReleaseService(NullLogger<LockReleaseService>.Instance),
            NullLogger<RideStartLock>.Instance);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AcquireAsync_ShouldTakeTheVehicleLockBeforeTheAccountLock()
    {
        await using var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation);

        _fakeDistributedLockProvider.Events.ShouldBe(
        [
            $"try {RideStartLock.VehicleLockName(_vehicleId)}",
            $"try {RideStartLock.AccountLockName(_accountId)}",
        ]);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheVehicleIsLocked_ShouldRefuseWithoutTryingTheAccount()
    {
        _fakeDistributedLockProvider.HoldByOther(RideStartLock.VehicleLockName(_vehicleId));

        await Should.ThrowAsync<BusinessException>(
            async () => await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation));

        _fakeDistributedLockProvider.Events.ShouldBe([$"try {RideStartLock.VehicleLockName(_vehicleId)}"]);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheAccountIsLocked_ShouldRefuseAndReleaseTheVehicle()
    {
        _fakeDistributedLockProvider.HoldByOther(RideStartLock.AccountLockName(_accountId));

        var exception = await Should.ThrowAsync<BusinessException>(
            async () => await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation));

        exception.Message.ShouldContain(_accountId.ToString());
        _fakeDistributedLockProvider.Events.ShouldBe(
        [
            $"try {RideStartLock.VehicleLockName(_vehicleId)}",
            $"try {RideStartLock.AccountLockName(_accountId)}",
            $"release {RideStartLock.VehicleLockName(_vehicleId)}",
        ]);
    }

    [Fact]
    public async Task DisposeAsync_ShouldReleaseTheAccountLockBeforeTheVehicleLock()
    {
        var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation);
        _fakeDistributedLockProvider.Events.Clear();

        await rideStartLease.DisposeAsync();

        _fakeDistributedLockProvider.Events.ShouldBe(
        [
            $"release {RideStartLock.AccountLockName(_accountId)}",
            $"release {RideStartLock.VehicleLockName(_vehicleId)}",
        ]);
    }

    [Fact]
    public async Task Token_WhenTheVehicleLockIsLost_ShouldBeCancelled()
    {
        await using var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation);

        _fakeDistributedLockProvider.Handles[0].Lose();

        rideStartLease.Token.IsCancellationRequested.ShouldBeTrue();
        rideStartLease.IsLockLost.ShouldBeTrue();
    }

    [Fact]
    public async Task Token_WhenTheAccountLockIsLost_ShouldBeCancelled()
    {
        await using var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation);

        _fakeDistributedLockProvider.Handles[1].Lose();

        rideStartLease.Token.IsCancellationRequested.ShouldBeTrue();
        rideStartLease.IsLockLost.ShouldBeTrue();
    }

    [Fact]
    public async Task Token_WhenTheCallerCancels_ShouldBeCancelledWithoutLosingTheLock()
    {
        using var callerSource = new CancellationTokenSource();
        await using var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, callerSource.Token);

        await callerSource.CancelAsync();

        rideStartLease.Token.IsCancellationRequested.ShouldBeTrue();
        rideStartLease.IsLockLost.ShouldBeFalse();
    }

    [Fact]
    public async Task DisposeAsync_WhenTheAccountLockCannotBeReleased_ShouldStillReleaseTheVehicleLockWithoutThrowing()
    {
        var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation);
        _fakeDistributedLockProvider.Handles[1].ThrowOnRelease = true;
        _fakeDistributedLockProvider.Events.Clear();

        await rideStartLease.DisposeAsync();

        _fakeDistributedLockProvider.Events.ShouldBe(
        [
            $"release {RideStartLock.AccountLockName(_accountId)}",
            $"release {RideStartLock.VehicleLockName(_vehicleId)}",
        ]);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheAccountIsLockedAndTheVehicleLockCannotBeReleased_ShouldStillRefuseWithTheConflict()
    {
        _fakeDistributedLockProvider.HoldByOther(RideStartLock.AccountLockName(_accountId));
        _fakeDistributedLockProvider.ThrowOnRelease = true;

        var exception = await Should.ThrowAsync<BusinessException>(
            async () => await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation));

        exception.Message.ShouldContain(_accountId.ToString());
    }

    [Fact]
    public async Task AcquireAsync_WhenTheLockStoreFailsOnTheVehicleLock_ShouldReturnALeaseWithoutLocks()
    {
        _fakeDistributedLockProvider.FailOn(RideStartLock.VehicleLockName(_vehicleId));

        await using var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation);

        rideStartLease.IsWithoutLocks.ShouldBeTrue();
        rideStartLease.IsLockLost.ShouldBeFalse();
        rideStartLease.Token.IsCancellationRequested.ShouldBeFalse();
        _fakeDistributedLockProvider.Events.ShouldBe([$"try {RideStartLock.VehicleLockName(_vehicleId)}"]);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheLockStoreFailsOnTheAccountLock_ShouldReleaseTheVehicleAndReturnALeaseWithoutLocks()
    {
        _fakeDistributedLockProvider.FailOn(RideStartLock.AccountLockName(_accountId));

        await using var rideStartLease = await _rideStartLock.AcquireAsync(_vehicleId, _accountId, Cancellation);

        rideStartLease.IsWithoutLocks.ShouldBeTrue();
        _fakeDistributedLockProvider.Events.ShouldBe(
        [
            $"try {RideStartLock.VehicleLockName(_vehicleId)}",
            $"try {RideStartLock.AccountLockName(_accountId)}",
            $"release {RideStartLock.VehicleLockName(_vehicleId)}",
        ]);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheCallerIsCancelledAndTheStoreFails_ShouldNotRunWithoutLocks()
    {
        _fakeDistributedLockProvider.FailOn(RideStartLock.VehicleLockName(_vehicleId));
        using var callerSource = new CancellationTokenSource();
        await callerSource.CancelAsync();

        await Should.ThrowAsync<InvalidOperationException>(
            async () => await _rideStartLock.AcquireAsync(_vehicleId, _accountId, callerSource.Token));
    }
}
