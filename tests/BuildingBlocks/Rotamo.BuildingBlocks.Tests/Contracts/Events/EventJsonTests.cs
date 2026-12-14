using Rotamo.Contracts.Events;
using Rotamo.Contracts.Events.Fleet;
using Rotamo.Contracts.Events.Rides;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Contracts.Events;

public sealed class EventJsonTests
{
    private static readonly DateTimeOffset _moment = new(2026, 12, 14, 10, 30, 0, TimeSpan.Zero);

    [Fact]
    public void SerializeThenDeserialize_WhenRideRequested_ShouldKeepEveryValue() =>
        RoundTrip(new RideRequested(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), _moment));

    [Fact]
    public void SerializeThenDeserialize_WhenRideStarted_ShouldKeepEveryValue() =>
        RoundTrip(new RideStarted(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), _moment));

    [Fact]
    public void SerializeThenDeserialize_WhenRideFinished_ShouldKeepEveryValue() =>
        RoundTrip(new RideFinished(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            _moment,
            _moment.AddMinutes(25),
            12345.6m,
            42));

    [Fact]
    public void SerializeThenDeserialize_WhenRideCancelled_ShouldKeepEveryValue() =>
        RoundTrip(new RideCancelled(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), _moment));

    [Fact]
    public void SerializeThenDeserialize_WhenRideFailed_ShouldKeepEveryValue() =>
        RoundTrip(new RideFailed(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Unlock timed out.", _moment));

    [Fact]
    public void SerializeThenDeserialize_WhenVehicleUnlocked_ShouldKeepEveryValue() =>
        RoundTrip(new VehicleUnlocked(Guid.CreateVersion7(), Guid.CreateVersion7(), _moment));

    [Fact]
    public void SerializeThenDeserialize_WhenVehicleUnlockFailed_ShouldKeepEveryValue() =>
        RoundTrip(new VehicleUnlockFailed(Guid.CreateVersion7(), Guid.CreateVersion7(), "Telematics refused.", _moment));

    [Fact]
    public void SerializeThenDeserialize_WhenVehicleStatusChanged_ShouldKeepEveryValue() =>
        RoundTrip(new VehicleStatusChanged(Guid.CreateVersion7(), "Available", "InUse", _moment));

    [Fact]
    public void Serialize_ShouldWriteCamelCaseNames()
    {
        var body = EventJson.Serialize(new VehicleUnlocked(Guid.CreateVersion7(), Guid.CreateVersion7(), _moment));

        System.Text.Encoding.UTF8.GetString(body).ShouldContain("\"vehicleId\"");
    }

    private static void RoundTrip<TEvent>(TEvent payload)
        where TEvent : IIntegrationEvent
    {
        var body = EventJson.Serialize(payload);

        EventJson.Deserialize<TEvent>(body).ShouldBe(payload);
    }
}
