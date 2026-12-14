using Microsoft.EntityFrameworkCore;
using Rotamo.Fleet.Domain.Abstractions;
using Rotamo.Fleet.Domain.Entities;
using Rotamo.Fleet.Infrastructure.Data.Contexts;

namespace Rotamo.Fleet.Infrastructure.Data.Repositories;

/// <summary>The SQL Server implementation of <see cref="IReservationRepository"/>.</summary>
/// <param name="fleetDbContext">The database context, shared with the vehicle repository.</param>
internal sealed class ReservationRepository(FleetDbContext fleetDbContext) : IReservationRepository
{
    /// <inheritdoc />
    public Task<Reservation?> FindByRideIdAsync(
        Guid rideId,
        CancellationToken cancellationToken) =>
        fleetDbContext.Reservations.FirstOrDefaultAsync(reservation => reservation.RideId == rideId, cancellationToken);

    /// <inheritdoc />
    public void Add(Reservation reservation) => fleetDbContext.Reservations.Add(reservation);
}
