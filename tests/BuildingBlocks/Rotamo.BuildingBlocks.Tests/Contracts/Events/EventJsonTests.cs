using System.Text.Json;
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

    [Fact]
    public void Deserialize_WhenTheBodyHasNoFields_ShouldThrowForEveryEvent()
    {
        AssertRefusesEmptyBody<RideRequested>();
        AssertRefusesEmptyBody<RideStarted>();
        AssertRefusesEmptyBody<RideFinished>();
        AssertRefusesEmptyBody<RideCancelled>();
        AssertRefusesEmptyBody<RideFailed>();
        AssertRefusesEmptyBody<VehicleUnlocked>();
        AssertRefusesEmptyBody<VehicleUnlockFailed>();
        AssertRefusesEmptyBody<VehicleStatusChanged>();
    }

    [Fact]
    public void Deserialize_WhenARequiredFieldIsMissing_ShouldThrow()
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(new { vehicleId = Guid.CreateVersion7(), rideId = Guid.CreateVersion7() });

        Should.Throw<JsonException>(() => EventJson.Deserialize<VehicleUnlocked>(body));
    }

    [Fact]
    public void Deserialize_WhenANonNullableFieldIsNull_ShouldThrow()
    {
        var body = JsonSerializer.SerializeToUtf8Bytes(new
        {
            vehicleId = Guid.CreateVersion7(),
            rideId = Guid.CreateVersion7(),
            reason = (string?)null,
            failedAt = _moment,
        });

        Should.Throw<JsonException>(() => EventJson.Deserialize<VehicleUnlockFailed>(body));
    }

    [Fact]
    public void Options_ShouldBeReadOnly() => EventJson.Options.IsReadOnly.ShouldBeTrue();

    private static void AssertRefusesEmptyBody<TEvent>()
        where TEvent : IIntegrationEvent
    {
        var body = "{}"u8.ToArray();

        Should.Throw<JsonException>(() => EventJson.Deserialize<TEvent>(body));
    }

    private static void RoundTrip<TEvent>(TEvent payload)
        where TEvent : IIntegrationEvent
    {
        var body = EventJson.Serialize(payload);

        EventJson.Deserialize<TEvent>(body).ShouldBe(payload);
    }
}
