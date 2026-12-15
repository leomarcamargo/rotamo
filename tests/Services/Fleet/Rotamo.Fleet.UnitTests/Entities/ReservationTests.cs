using Microsoft.Extensions.Time.Testing;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Domain.Enums;
using Shouldly;

namespace Rotamo.Fleet.UnitTests.Entities;

public sealed class ReservationTests
{
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void TryAccept_WhenTheVersionIsNewer_ShouldAcceptAndRemember()
    {
        var reservation = ReservationIn(ReservationStatus.Active);

        reservation.TryAccept(1).ShouldBeTrue();
        reservation.TryAccept(3).ShouldBeTrue();

        reservation.RideVersion.ShouldBe(3);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(2)]
    public void TryAccept_WhenTheVersionIsNotNewer_ShouldRefuseAndKeepTheLastOne(long version)
    {
        var reservation = ReservationIn(ReservationStatus.Active);
        reservation.TryAccept(3);

        reservation.TryAccept(version).ShouldBeFalse();

        reservation.RideVersion.ShouldBe(3);
    }

    [Theory]
    [InlineData(ReservationStatus.Active, true)]
    [InlineData(ReservationStatus.Confirmed, true)]
    [InlineData(ReservationStatus.Released, false)]
    [InlineData(ReservationStatus.Expired, false)]
    public void Holds_ShouldDependOnTheStatus(
        ReservationStatus status,
        bool holds) =>
        ReservationIn(status).Holds(_timeProvider).ShouldBe(holds);

    [Theory]
    [InlineData(ReservationStatus.Active, false)]
    [InlineData(ReservationStatus.Confirmed, true)]
    public void Holds_WhenTheDeadlinePassed_ShouldOnlyHoldIfConfirmed(
        ReservationStatus status,
        bool holds)
    {
        var reservation = ReservationIn(status);

        _timeProvider.Advance(TimeSpan.FromMinutes(5));

        reservation.Holds(_timeProvider).ShouldBe(holds);
    }

    [Theory]
    [InlineData(ReservationStatus.Active)]
    [InlineData(ReservationStatus.Confirmed)]
    public void Release_WhenTheReservationHoldsTheVehicle_ShouldReleaseIt(ReservationStatus status)
    {
        var reservation = ReservationIn(status);

        reservation.Release();

        reservation.Status.ShouldBe(ReservationStatus.Released);
    }

    [Theory]
    [InlineData(ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Released)]
    [InlineData(ReservationStatus.Expired)]
    public void Confirm_WhenTheReservationIsNotActive_ShouldRefuseAndChangeNothing(ReservationStatus status) =>
        ShouldRefuse(status, reservation => reservation.Confirm());

    [Theory]
    [InlineData(ReservationStatus.Confirmed)]
    [InlineData(ReservationStatus.Released)]
    [InlineData(ReservationStatus.Expired)]
    public void Expire_WhenTheReservationIsNotActive_ShouldRefuseAndChangeNothing(ReservationStatus status) =>
        ShouldRefuse(status, reservation => reservation.Expire());

    [Theory]
    [InlineData(ReservationStatus.Released)]
    [InlineData(ReservationStatus.Expired)]
    public void Release_WhenTheReservationIsOver_ShouldRefuseAndChangeNothing(ReservationStatus status) =>
        ShouldRefuse(status, reservation => reservation.Release());

    private void ShouldRefuse(
        ReservationStatus status,
        Action<Reservation> transition)
    {
        var reservation = ReservationIn(status);

        Should.Throw<BusinessException>(() => transition(reservation));

        reservation.Status.ShouldBe(status);
    }

    // Reaches each status through the transitions, starting where reservations come from: the vehicle.
    private Reservation ReservationIn(ReservationStatus status)
    {
        var vehicle = Vehicle.Create("ABC-1234", "Compact", VehicleCategory.Economy, EnergyType.Electric);
        var reservation = vehicle.Reserve(Guid.CreateVersion7(), _timeProvider.GetUtcNow().AddMinutes(5), _timeProvider);

        switch (status)
        {
            case ReservationStatus.Confirmed:
                reservation.Confirm();
                break;

            case ReservationStatus.Released:
                reservation.Release();
                break;

            case ReservationStatus.Expired:
                reservation.Expire();
                break;
        }

        reservation.Status.ShouldBe(status);
        return reservation;
    }
}
