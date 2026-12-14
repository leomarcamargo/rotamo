using Rotamo.Gateway.API.Middlewares;
using Shouldly;

namespace Rotamo.Gateway.UnitTests.Middlewares;

public sealed class CorrelationIdMiddlewareTests
{
    [Theory]
    [InlineData("abc")]
    [InlineData("0f8fad5bd9cb469fa16570867728950e")]
    [InlineData("client-trace_42")]
    public void ReadValid_WhenTheValueIsWellFormed_ShouldReturnIt(string value) =>
        CorrelationIdMiddleware.ReadValid(value).ShouldBe(value);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("has space")]
    [InlineData("semi;colon")]
    [InlineData("line\nbreak")]
    [InlineData("acentuação")]
    public void ReadValid_WhenTheValueIsEmptyOrNotWellFormed_ShouldReturnNull(string? value) =>
        CorrelationIdMiddleware.ReadValid(value).ShouldBeNull();

    [Fact]
    public void ReadValid_WhenTheValueIsLongerThanTheLimit_ShouldReturnNull() =>
        CorrelationIdMiddleware.ReadValid(new string('a', 65)).ShouldBeNull();

    [Fact]
    public void ReadValid_WhenTheValueHasTheLongestAllowedLength_ShouldReturnIt() =>
        CorrelationIdMiddleware.ReadValid(new string('a', 64)).ShouldNotBeNull();
}
