using Rotamo.Contracts.Events;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Contracts.Events;

public sealed class EventEnvelopeTests
{
    private static EventEnvelope CreateEnvelope(string? traceparent) =>
        new(
            Guid.CreateVersion7(),
            "ride.finished.v1",
            "rides",
            new DateTimeOffset(2026, 12, 14, 10, 30, 0, TimeSpan.FromHours(-3)),
            Guid.CreateVersion7().ToString(),
            Guid.CreateVersion7().ToString(),
            traceparent,
            7);

    [Fact]
    public void FromHeaders_ShouldReadWhatToHeadersWrote()
    {
        var envelope = CreateEnvelope("00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01");

        var read = EventEnvelope.FromHeaders(new Dictionary<string, object?>(envelope.ToHeaders()));

        read.ShouldBe(envelope);
    }

    [Fact]
    public void FromHeaders_WhenTheBrokerDeliversBytes_ShouldReadThem()
    {
        var envelope = CreateEnvelope(null);
        var headers = envelope.ToHeaders().ToDictionary(
            header => header.Key,
            header => (object?)System.Text.Encoding.UTF8.GetBytes((string)header.Value!));

        EventEnvelope.FromHeaders(headers).ShouldBe(envelope);
    }

    [Fact]
    public void ToHeaders_WhenThereIsNoTraceparent_ShouldOmitIt()
    {
        var headers = CreateEnvelope(null).ToHeaders();

        headers.ContainsKey(EventHeaders.Traceparent).ShouldBeFalse();
    }

    [Fact]
    public void FromHeaders_WhenARequiredHeaderIsMissing_ShouldThrow()
    {
        var headers = new Dictionary<string, object?>(CreateEnvelope(null).ToHeaders());
        headers.Remove(EventHeaders.CorrelationId);

        Should.Throw<FormatException>(() => EventEnvelope.FromHeaders(headers));
    }

    [Theory]
    [InlineData(EventHeaders.Id, "not-a-guid")]
    [InlineData(EventHeaders.Time, "yesterday-ish")]
    [InlineData(EventHeaders.AggregateVersion, "abc")]
    [InlineData(EventHeaders.AggregateVersion, "-1")]
    [InlineData(EventHeaders.AggregateVersion, "99999999999999999999")]
    public void FromHeaders_WhenAHeaderIsMalformedOrOutOfRange_ShouldThrowFormatException(
        string header,
        string value)
    {
        var headers = new Dictionary<string, object?>(CreateEnvelope(null).ToHeaders())
        {
            [header] = value,
        };

        Should.Throw<FormatException>(() => EventEnvelope.FromHeaders(headers));
    }
}
