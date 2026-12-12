using System.Security.Claims;
using Rotamo.Infrastructure.CrossCutting.Security.Constants;
using Rotamo.Infrastructure.CrossCutting.Security.Extensions;
using Shouldly;

namespace Rotamo.BuildingBlocks.Tests.Security;

public sealed class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetSubjectId_ShouldReturnTheSubject()
    {
        var subject = Guid.NewGuid();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SecurityClaimTypes.Subject, subject.ToString())]));

        user.GetSubjectId().ShouldBe(subject);
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("")]
    public void GetSubjectId_WhenTheSubjectIsNotAGuid_ShouldReturnEmpty(string subject)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(SecurityClaimTypes.Subject, subject)]));

        user.GetSubjectId().ShouldBe(Guid.Empty);
    }

    [Fact]
    public void GetSubjectId_WhenThereIsNoSubject_ShouldReturnEmpty()
    {
        new ClaimsPrincipal(new ClaimsIdentity()).GetSubjectId().ShouldBe(Guid.Empty);
    }
}
