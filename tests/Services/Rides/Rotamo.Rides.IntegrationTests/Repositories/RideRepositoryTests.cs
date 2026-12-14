using Microsoft.Extensions.DependencyInjection;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Rides.Domain.Abstractions;
using Rotamo.Rides.Domain.Entities;
using Rotamo.Rides.Domain.Enums;
using Rotamo.Rides.IntegrationTests.Fixtures;
using Shouldly;

namespace Rotamo.Rides.IntegrationTests.Repositories;

/// <summary>Proves the rule in the database itself, bypassing the lock and the checks of the use cases.</summary>
[Collection(RidesApiDefinition.Name)]
public sealed class RideRepositoryTests(RidesApiFactory ridesApiFactory)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddAsync_WhenTheVehicleHasAnActiveRide_ShouldThrowBusinessException()
    {
        var vehicleId = Guid.NewGuid();
        await AddAsync(Ride.Request(vehicleId, Guid.NewGuid()));

        var exception = await Should.ThrowAsync<BusinessException>(() => AddAsync(Ride.Request(vehicleId, Guid.NewGuid())));

        exception.Message.ShouldContain("vehicle");
    }

    [Fact]
    public async Task AddAsync_WhenTheAccountHasAnActiveRide_ShouldThrowBusinessException()
    {
        var accountId = Guid.NewGuid();
        await AddAsync(Ride.Request(Guid.NewGuid(), accountId));

        var exception = await Should.ThrowAsync<BusinessException>(() => AddAsync(Ride.Request(Guid.NewGuid(), accountId)));

        exception.Message.ShouldContain("account");
    }

    [Fact]
    public async Task AddAsync_WhenTheEarlierRideEnded_ShouldAllowANewRide()
    {
        var vehicleId = Guid.NewGuid();
        var accountId = Guid.NewGuid();
        var first = Ride.Request(vehicleId, accountId);
        await AddAsync(first);

        await using (var scope = ridesApiFactory.Services.CreateAsyncScope())
        {
            var rideRepository = scope.ServiceProvider.GetRequiredService<IRideRepository>();
            var loaded = (await rideRepository.FindByIdAsync(first.Id, accountId, Cancellation))!;
            loaded.Cancel(TimeProvider.System);
            await rideRepository.SaveChangesAsync(Cancellation);
        }

        await AddAsync(Ride.Request(vehicleId, accountId));
    }

    [Fact]
    public async Task SaveChangesAsync_WhenTheRideWasChangedByAnotherRequest_ShouldThrowBusinessException()
    {
        var ride = Ride.Request(Guid.NewGuid(), Guid.NewGuid());
        ride.Start(TimeProvider.System);
        await AddAsync(ride);
        var accountId = ride.AccountId;

        await using var firstScope = ridesApiFactory.Services.CreateAsyncScope();
        await using var secondScope = ridesApiFactory.Services.CreateAsyncScope();
        var firstRideRepository = firstScope.ServiceProvider.GetRequiredService<IRideRepository>();
        var secondRideRepository = secondScope.ServiceProvider.GetRequiredService<IRideRepository>();
        var finishing = (await firstRideRepository.FindByIdAsync(ride.Id, accountId, Cancellation))!;
        var cancelling = (await secondRideRepository.FindByIdAsync(ride.Id, accountId, Cancellation))!;

        finishing.Finish(1, 1, TimeProvider.System);
        await firstRideRepository.SaveChangesAsync(Cancellation);
        cancelling.Cancel(TimeProvider.System);

        await Should.ThrowAsync<BusinessException>(() => secondRideRepository.SaveChangesAsync(Cancellation));
        await using var readScope = ridesApiFactory.Services.CreateAsyncScope();
        var stored = await readScope.ServiceProvider.GetRequiredService<IRideRepository>().FindByIdAsync(ride.Id, accountId, Cancellation);
        stored!.Status.ShouldBe(RideStatus.Finished);
    }

    private async Task AddAsync(Ride ride)
    {
        await using var scope = ridesApiFactory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IRideRepository>().AddAsync(ride, Cancellation);
    }
}
