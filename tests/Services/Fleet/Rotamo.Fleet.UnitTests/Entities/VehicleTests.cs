using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Domain.Enums;
using Shouldly;

namespace Rotamo.Fleet.UnitTests.Entities;

public sealed class VehicleTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero));

    private DateTimeOffset Deadline => _timeProvider.GetUtcNow().AddMinutes(5);

    [Fact]
    public void ReplacePhoto_WhenThereIsNoPhoto_ShouldReturnNull()
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);
        var fileId = Guid.CreateVersion7();

        var previous = vehicle.ReplacePhoto(fileId);

        previous.ShouldBeNull();
        vehicle.PhotoFileId.ShouldBe(fileId);
    }

    [Fact]
    public void ReplacePhoto_WhenThereIsAPhoto_ShouldReturnThePreviousOne()
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);
        var first = Guid.CreateVersion7();
        vehicle.ReplacePhoto(first);

        var previous = vehicle.ReplacePhoto(Guid.CreateVersion7());

        previous.ShouldBe(first);
    }

    [Fact]
    public void ReplacePhoto_WhenTheFileIsEmpty_ShouldThrow()
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);

        Should.Throw<ArgumentException>(() => vehicle.ReplacePhoto(Guid.Empty));
    }

    [Fact]
    public void RemovePhoto_WhenThereIsAPhoto_ShouldClearItAndReturnIt()
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);
        var fileId = Guid.CreateVersion7();
        vehicle.ReplacePhoto(fileId);

        var removed = vehicle.RemovePhoto();

        removed.ShouldBe(fileId);
        vehicle.PhotoFileId.ShouldBeNull();
    }

    [Fact]
    public void RemovePhoto_WhenThereIsNoPhoto_ShouldReturnNull()
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);

        vehicle.RemovePhoto().ShouldBeNull();
    }

    [Fact]
    public void Create_ShouldReturnAnAvailableVehicle()
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);

        vehicle.Id.ShouldNotBe(Guid.Empty);
        vehicle.Plate.ShouldBe("ABC-1234");
        vehicle.Model.ShouldBe("Compact");
        vehicle.Category.ShouldBe(VehicleCategory.Economy);
        vehicle.EnergyType.ShouldBe(EnergyType.Electric);
        vehicle.Status.ShouldBe(VehicleStatus.Available);
        vehicle.RideId.ShouldBeNull();
        vehicle.ReservedUntil.ShouldBeNull();
    }

    [Theory]
    [InlineData(default(VehicleCategory), EnergyType.Electric)]
    [InlineData(VehicleCategory.Economy, default(EnergyType))]
    public void Create_WhenTheCategoryOrEnergyTypeIsUndefined_ShouldThrow(
        VehicleCategory category,
        EnergyType energyType) =>
        Should.Throw<ArgumentOutOfRangeException>(() => Vehicle.Create("ABC-1234", "Compact", category, energyType));

    [Fact]
    public void Update_ShouldChangeTheRegistrationDataAndKeepTheStatus()
    {
        var vehicle = VehicleIn(VehicleStatus.Reserved);

        vehicle.Update("XYZ-9876", "Sedan", VehicleCategory.Premium, EnergyType.Combustion);

        vehicle.Plate.ShouldBe("XYZ-9876");
        vehicle.Model.ShouldBe("Sedan");
        vehicle.Category.ShouldBe(VehicleCategory.Premium);
        vehicle.EnergyType.ShouldBe(EnergyType.Combustion);
        vehicle.Status.ShouldBe(VehicleStatus.Reserved);
    }

    [Fact]
    public void Reserve_WhenTheVehicleIsAvailable_ShouldHoldItForTheRide()
    {
        var vehicle = VehicleIn(VehicleStatus.Available);
        var rideId = Guid.CreateVersion7();
        var until = Deadline;

        var reservation = vehicle.Reserve(rideId, until, _timeProvider);

        vehicle.Status.ShouldBe(VehicleStatus.Reserved);
        vehicle.RideId.ShouldBe(rideId);
        vehicle.ReservedUntil.ShouldBe(until);
        reservation.RideId.ShouldBe(rideId);
        reservation.VehicleId.ShouldBe(vehicle.Id);
        reservation.ExpiresAt.ShouldBe(until);
        reservation.Status.ShouldBe(ReservationStatus.Active);
    }

    [Theory]
    [InlineData(VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.InRide)]
    [InlineData(VehicleStatus.Maintenance)]
    [InlineData(VehicleStatus.Unavailable)]
    public void Reserve_WhenTheVehicleIsNotAvailable_ShouldRefuseAndChangeNothing(VehicleStatus status) =>
        ShouldRefuse(status, vehicle => vehicle.Reserve(Guid.CreateVersion7(), Deadline, _timeProvider));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Reserve_WhenTheDeadlineIsNotInTheFuture_ShouldThrow(int seconds)
    {
        var vehicle = VehicleIn(VehicleStatus.Available);
        var until = _timeProvider.GetUtcNow().AddSeconds(seconds);

        Should.Throw<ArgumentOutOfRangeException>(() => vehicle.Reserve(Guid.CreateVersion7(), until, _timeProvider));

        vehicle.Status.ShouldBe(VehicleStatus.Available);
    }

    [Fact]
    public void Reserve_WhenNoRideIsGiven_ShouldThrow()
    {
        var vehicle = VehicleIn(VehicleStatus.Available);

        Should.Throw<ArgumentException>(() => vehicle.Reserve(Guid.Empty, Deadline, _timeProvider));

        vehicle.Status.ShouldBe(VehicleStatus.Available);
    }

    [Fact]
    public void ConfirmRide_WhenTheVehicleIsReserved_ShouldPutItInRide()
    {
        var vehicle = VehicleIn(VehicleStatus.Reserved);
        var rideId = vehicle.RideId!.Value;

        vehicle.ConfirmRide(rideId, _timeProvider);

        vehicle.Status.ShouldBe(VehicleStatus.InRide);
        vehicle.RideId.ShouldBe(rideId);
        vehicle.ReservedUntil.ShouldBeNull();
    }

    [Theory]
    [InlineData(VehicleStatus.Available)]
    [InlineData(VehicleStatus.InRide)]
    [InlineData(VehicleStatus.Maintenance)]
    [InlineData(VehicleStatus.Unavailable)]
    public void ConfirmRide_WhenTheVehicleIsNotReserved_ShouldRefuseAndChangeNothing(VehicleStatus status) =>
        ShouldRefuse(status, vehicle => vehicle.ConfirmRide(vehicle.RideId ?? Guid.CreateVersion7(), _timeProvider));

    [Fact]
    public void ConfirmRide_WhenAnotherRideHoldsTheVehicle_ShouldRefuseAndChangeNothing() =>
        ShouldRefuse(VehicleStatus.Reserved, vehicle => vehicle.ConfirmRide(Guid.CreateVersion7(), _timeProvider));

    [Fact]
    public void ConfirmRide_WhenTheReservationExpired_ShouldRefuseAndChangeNothing() =>
        ShouldRefuse(VehicleStatus.Reserved, vehicle =>
        {
            _timeProvider.Advance(TimeSpan.FromMinutes(5));
            vehicle.ConfirmRide(vehicle.RideId!.Value, _timeProvider);
        });

    [Theory]
    [InlineData(VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.InRide)]
    public void Release_WhenAnotherRideHoldsTheVehicle_ShouldRefuseAndChangeNothing(VehicleStatus status) =>
        ShouldRefuse(status, vehicle => vehicle.Release(Guid.CreateVersion7()));

    [Theory]
    [InlineData(VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.InRide)]
    public void Release_WhenARideHoldsTheVehicle_ShouldMakeItAvailable(VehicleStatus status)
    {
        var vehicle = VehicleIn(status);

        vehicle.Release(vehicle.RideId!.Value);

        vehicle.Status.ShouldBe(VehicleStatus.Available);
        vehicle.RideId.ShouldBeNull();
        vehicle.ReservedUntil.ShouldBeNull();
    }

    [Theory]
    [InlineData(VehicleStatus.Available)]
    [InlineData(VehicleStatus.Maintenance)]
    [InlineData(VehicleStatus.Unavailable)]
    public void Release_WhenNoRideHoldsTheVehicle_ShouldRefuseAndChangeNothing(VehicleStatus status) =>
        ShouldRefuse(status, vehicle => vehicle.Release(Guid.CreateVersion7()));

    [Theory]
    [InlineData(VehicleStatus.Available)]
    [InlineData(VehicleStatus.Unavailable)]
    public void PutInMaintenance_WhenTheVehicleIsIdle_ShouldPutItInMaintenance(VehicleStatus status)
    {
        var vehicle = VehicleIn(status);

        vehicle.PutInMaintenance();

        vehicle.Status.ShouldBe(VehicleStatus.Maintenance);
    }

    [Theory]
    [InlineData(VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.InRide)]
    [InlineData(VehicleStatus.Maintenance)]
    public void PutInMaintenance_WhenTheVehicleIsHeldOrAlreadyThere_ShouldRefuseAndChangeNothing(VehicleStatus status) =>
        ShouldRefuse(status, vehicle => vehicle.PutInMaintenance());

    [Fact]
    public void MarkUnavailable_WhenTheVehicleIsAvailable_ShouldMakeItUnavailable()
    {
        var vehicle = VehicleIn(VehicleStatus.Available);

        vehicle.MarkUnavailable();

        vehicle.Status.ShouldBe(VehicleStatus.Unavailable);
    }

    [Theory]
    [InlineData(VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.InRide)]
    [InlineData(VehicleStatus.Maintenance)]
    [InlineData(VehicleStatus.Unavailable)]
    public void MarkUnavailable_WhenTheVehicleIsNotAvailable_ShouldRefuseAndChangeNothing(VehicleStatus status) =>
        ShouldRefuse(status, vehicle => vehicle.MarkUnavailable());

    [Theory]
    [InlineData(VehicleStatus.Maintenance)]
    [InlineData(VehicleStatus.Unavailable)]
    public void Activate_WhenTheVehicleIsOutOfTheOffer_ShouldMakeItAvailable(VehicleStatus status)
    {
        var vehicle = VehicleIn(status);

        vehicle.Activate();

        vehicle.Status.ShouldBe(VehicleStatus.Available);
    }

    [Theory]
    [InlineData(VehicleStatus.Available)]
    [InlineData(VehicleStatus.Reserved)]
    [InlineData(VehicleStatus.InRide)]
    public void Activate_WhenTheVehicleIsOfferedOrHeld_ShouldRefuseAndChangeNothing(VehicleStatus status) =>
        ShouldRefuse(status, vehicle => vehicle.Activate());

    [Fact]
    public void Create_ShouldStartAtVersionOne() =>
        Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric).Version.ShouldBe(1);

    [Fact]
    public void Reserve_ConfirmRideAndRelease_ShouldAdvanceTheVersionEachTime()
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);
        var rideId = Guid.CreateVersion7();

        vehicle.Reserve(rideId, Deadline, _timeProvider);
        vehicle.ConfirmRide(rideId, _timeProvider);
        vehicle.Release(rideId);

        vehicle.Version.ShouldBe(4);
    }

    private void ShouldRefuse(
        VehicleStatus status,
        Action<Vehicle> transition)
    {
        var vehicle = VehicleIn(status);
        var rideId = vehicle.RideId;
        var reservedUntil = vehicle.ReservedUntil;

        Should.Throw<BusinessException>(() => transition(vehicle));

        vehicle.Status.ShouldBe(status);
        vehicle.RideId.ShouldBe(rideId);
        vehicle.ReservedUntil.ShouldBe(reservedUntil);
    }

    // Reaches each status through the transitions, as the application would.
    private Vehicle VehicleIn(VehicleStatus status)
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);

        switch (status)
        {
            case VehicleStatus.Reserved:
                vehicle.Reserve(Guid.CreateVersion7(), Deadline, _timeProvider);
                break;

            case VehicleStatus.InRide:
                var reservation = vehicle.Reserve(Guid.CreateVersion7(), Deadline, _timeProvider);
                vehicle.ConfirmRide(reservation.RideId, _timeProvider);
                break;

            case VehicleStatus.Maintenance:
                vehicle.PutInMaintenance();
                break;

            case VehicleStatus.Unavailable:
                vehicle.MarkUnavailable();
                break;
        }

        vehicle.Status.ShouldBe(status);
        return vehicle;
    }
}
