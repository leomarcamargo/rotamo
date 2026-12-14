using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rotamo.Rides.Application.Options;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Options;

[Collection(RidesApiDefinition.Name)]
public sealed class RideLockOptionsTests(RidesApiFactory ridesApiFactory)
{
    [Fact]
    public void AcquireTimeout_ShouldDefaultToHalfASecond()
    {
        var rideLockOptions = ridesApiFactory.Services.GetRequiredService<IOptions<RideLockOptions>>();

        rideLockOptions.Value.AcquireTimeout.ShouldBe(TimeSpan.FromMilliseconds(500));
    }

    [Fact]
    public void AcquireTimeout_WhenConfigured_ShouldBeBoundFromConfiguration()
    {
        using var factory = ridesApiFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("RideLocks:AcquireTimeout", "00:00:02"));

        var rideLockOptions = factory.Services.GetRequiredService<IOptions<RideLockOptions>>();

        rideLockOptions.Value.AcquireTimeout.ShouldBe(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void AcquireTimeout_WhenAboveTheLimit_ShouldFailTheStart()
    {
        using var factory = ridesApiFactory.WithWebHostBuilder(builder =>
            builder.UseSetting("RideLocks:AcquireTimeout", "00:01:00"));

        Should.Throw<OptionsValidationException>(() => factory.Services);
    }
}
