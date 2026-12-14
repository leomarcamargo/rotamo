using System.Net;
using Rotamo.Backoffice.ApiClients.Exceptions;
using Rotamo.Backoffice.Authentication.Exceptions;
using Rotamo.Backoffice.Formatting;
using Shouldly;

namespace Rotamo.Backoffice.UnitTests.Formatting;

public sealed class ErrorMessagesTests
{
    [Fact]
    public void Describe_WhenTheSessionExpired_ShouldAskToSignInAgain()
    {
        var error = ErrorMessages.Describe(new SessionExpiredException());

        error.SessionExpired.ShouldBeTrue();
    }

    [Fact]
    public void Describe_WhenAnApiRefused_ShouldShowItsMessage()
    {
        var error = ErrorMessages.Describe(new ApiException(HttpStatusCode.Conflict, "The plate is taken"));

        error.Message.ShouldBe("The plate is taken");
        error.SessionExpired.ShouldBeFalse();
    }

    [Fact]
    public void Describe_WhenAServiceDidNotAnswer_ShouldNotShowTheTechnicalMessage()
    {
        var error = ErrorMessages.Describe(new HttpRequestException("Connection refused to http://fleet:5102"));

        error.Message.ShouldNotContain("5102");
    }

    [Fact]
    public void IsExpected_WhenThePageCancelledTheCall_ShouldBeFalse()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        ErrorMessages.IsExpected(new OperationCanceledException(), source.Token).ShouldBeFalse();
    }

    [Fact]
    public void IsExpected_WhenItIsABug_ShouldBeFalse()
    {
        ErrorMessages.IsExpected(new InvalidOperationException(), CancellationToken.None).ShouldBeFalse();
    }
}
