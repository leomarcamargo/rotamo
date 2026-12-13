using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Rotamo.Rides.Domain.Enums;
using Rotamo.Rides.Infrastructure.Data.Contexts;
using Rotamo.Rides.IntegrationTests.Extensions;

namespace Rotamo.Rides.IntegrationTests.Fixtures;

/// <summary>Sends ride starts at the same instant and reads back what the database kept.</summary>
public static class RideLoad
{
    /// <summary>Starts every ride at once, released together by a gate, and returns the status code of each.</summary>
    /// <param name="httpClient">The client of the Rides API.</param>
    /// <param name="starts">The vehicle and the account of each start.</param>
    /// <param name="cancellationToken">The token of the test.</param>
    /// <returns>The status codes, in the order of the starts.</returns>
    public static async Task<IReadOnlyList<HttpStatusCode>> StartAllAsync(
        HttpClient httpClient,
        IReadOnlyList<(Guid VehicleId, Guid AccountId)> starts,
        CancellationToken cancellationToken)
    {
        var gate = new TaskCompletionSource();
        var requests = starts.Select(start => StartWhenOpenAsync(httpClient, start, gate.Task, cancellationToken)).ToArray();

        gate.SetResult();
        return await Task.WhenAll(requests);
    }

    /// <summary>Counts the rides that are active, by the vehicle or by the account, straight from the database.</summary>
    /// <param name="ridesApiFactory">The factory that hosts the API and the database.</param>
    /// <param name="vehicleId">The vehicle to count, or <see langword="null"/>.</param>
    /// <param name="accountId">The account to count, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">The token of the test.</param>
    /// <returns>The number of active rides that match.</returns>
    public static async Task<int> CountActiveAsync(
        RidesApiFactory ridesApiFactory,
        Guid? vehicleId,
        Guid? accountId,
        CancellationToken cancellationToken)
    {
        await using var scope = ridesApiFactory.Services.CreateAsyncScope();
        var ridesDbContext = scope.ServiceProvider.GetRequiredService<RidesDbContext>();

        return await ridesDbContext.Rides
            .Where(ride => ride.Status == RideStatus.Pending || ride.Status == RideStatus.InProgress)
            .Where(ride => vehicleId == null || ride.VehicleId == vehicleId)
            .Where(ride => accountId == null || ride.AccountId == accountId)
            .CountAsync(cancellationToken);
    }

    private static async Task<HttpStatusCode> StartWhenOpenAsync(
        HttpClient httpClient,
        (Guid VehicleId, Guid AccountId) start,
        Task gate,
        CancellationToken cancellationToken)
    {
        await gate;

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/rides")
        {
            Content = JsonContent.Create(new { vehicleId = start.VehicleId }),
        };
        request.WithAccount(start.AccountId);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        return response.StatusCode;
    }
}
