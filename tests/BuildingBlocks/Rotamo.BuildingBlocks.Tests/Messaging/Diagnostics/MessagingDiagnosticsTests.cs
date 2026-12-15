using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Diagnostics;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Diagnostics;

public sealed class MessagingDiagnosticsTests
{
    [Fact]
    public void ParseTraceparent_WhenTheValueIsValid_ShouldReadTheTraceAndSpan()
    {
        var context = MessagingDiagnostics.ParseTraceparent("00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01");

        context.TraceId.ToString().ShouldBe("0af7651916cd43dd8448eb211c80319c");
        context.SpanId.ToString().ShouldBe("b7ad6b7169203331");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-traceparent")]
    public void ParseTraceparent_WhenTheValueIsMissingOrMalformed_ShouldReturnDefault(string? traceparent)
    {
        MessagingDiagnostics.ParseTraceparent(traceparent).ShouldBe(default);
    }
}
