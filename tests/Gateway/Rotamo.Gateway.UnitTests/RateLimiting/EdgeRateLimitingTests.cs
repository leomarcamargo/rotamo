using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Rotamo.Gateway.API.Options;
using Rotamo.Gateway.API.RateLimiting;
using Shouldly;

namespace Rotamo.Gateway.UnitTests.RateLimiting;

public sealed class EdgeRateLimitingTests
{
    private static readonly RateLimitingOptions _options = new()
    {
        UserPermitLimit = 2,
        IpPermitLimit = 4,
        Window = TimeSpan.FromMinutes(1),
    };

    [Fact]
    public void GetUserId_WhenTheCallerHasASubject_ShouldReturnIt()
    {
        var context = Context("10.0.0.1", subject: "account-1");

        EdgeRateLimiting.GetUserId(context).ShouldBe("account-1");
    }

    [Fact]
    public void GetUserId_WhenTheCallerIsAnonymous_ShouldReturnNull() =>
        EdgeRateLimiting.GetUserId(Context("10.0.0.1")).ShouldBeNull();

    [Fact]
    public void Acquire_WhenAUserExceedsTheUserLimit_ShouldRefuseOnlyThatUser()
    {
        using var limiter = EdgeRateLimiting.CreateLimiter(_options);

        Acquire(limiter, Context("10.0.0.1", "account-1")).ShouldBeTrue();
        Acquire(limiter, Context("10.0.0.2", "account-1")).ShouldBeTrue();
        Acquire(limiter, Context("10.0.0.3", "account-1")).ShouldBeFalse();
        Acquire(limiter, Context("10.0.0.4", "account-2")).ShouldBeTrue();
    }

    [Fact]
    public void Acquire_WhenAnAddressExceedsTheIpLimit_ShouldRefuseEvenAnonymousCallers()
    {
        using var limiter = EdgeRateLimiting.CreateLimiter(_options);

        for (var attempt = 0; attempt < 4; attempt++)
        {
            Acquire(limiter, Context("10.0.0.1")).ShouldBeTrue();
        }

        Acquire(limiter, Context("10.0.0.1")).ShouldBeFalse();
        Acquire(limiter, Context("10.0.0.2")).ShouldBeTrue();
    }

    [Fact]
    public void Acquire_WhenSeveralUsersShareAnAddress_ShouldCountThemAllAgainstTheIpLimit()
    {
        using var limiter = EdgeRateLimiting.CreateLimiter(_options);

        Acquire(limiter, Context("10.0.0.1", "account-1")).ShouldBeTrue();
        Acquire(limiter, Context("10.0.0.1", "account-2")).ShouldBeTrue();
        Acquire(limiter, Context("10.0.0.1", "account-3")).ShouldBeTrue();
        Acquire(limiter, Context("10.0.0.1", "account-4")).ShouldBeTrue();
        Acquire(limiter, Context("10.0.0.1", "account-5")).ShouldBeFalse();
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    public void Acquire_WhenThePathIsAHealthProbe_ShouldNeverRefuse(string path)
    {
        using var limiter = EdgeRateLimiting.CreateLimiter(_options);

        for (var attempt = 0; attempt < 20; attempt++)
        {
            Acquire(limiter, Context("10.0.0.1", path: path)).ShouldBeTrue();
        }
    }

    private static bool Acquire(
        System.Threading.RateLimiting.PartitionedRateLimiter<HttpContext> limiter,
        HttpContext context)
    {
        using var lease = limiter.AttemptAcquire(context);

        return lease.IsAcquired;
    }

    private static DefaultHttpContext Context(
        string ip,
        string? subject = null,
        string path = "/api/v1/rides")
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(ip);
        context.Request.Path = path;

        if (subject is not null)
            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", subject)], "test"));

        return context;
    }
}
