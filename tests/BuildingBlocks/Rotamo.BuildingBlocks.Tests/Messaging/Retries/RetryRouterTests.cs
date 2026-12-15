using Rotamo.Infrastructure.CrossCutting.RabbitMQ.Retries;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Messaging.Retries;

public sealed class RetryRouterTests
{
    [Theory]
    [InlineData(0, "fleet.rides-events.retry.10s")]
    [InlineData(1, "fleet.rides-events.retry.1m")]
    [InlineData(2, "fleet.rides-events.retry.5m")]
    public void NextDelayQueue_WhenDelaysRemain_ShouldReturnTheNextStepOfTheLadder(
        int attempt,
        string expected)
    {
        RetryRouter.NextDelayQueue("fleet.rides-events", attempt).ShouldBe(expected);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(-1)]
    public void NextDelayQueue_WhenTheDelaysAreExhausted_ShouldReturnNull(int attempt)
    {
        RetryRouter.NextDelayQueue("fleet.rides-events", attempt).ShouldBeNull();
    }
}
