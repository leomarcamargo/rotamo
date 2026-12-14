using Rotamo.Fleet.Domain.Entities;

namespace Rotamo.Fleet.Domain.Abstractions;

/// <summary>Stores the reservations of the vehicles, one per ride.</summary>
public interface IReservationRepository
{
    /// <summary>Reads the reservation of a ride. A change made to it is saved with the next save of a vehicle.</summary>
    /// <param name="rideId">The ride.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The reservation, or <see langword="null"/>.</returns>
    Task<Reservation?> FindByRideIdAsync(
        Guid rideId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Marks a reservation for insertion. It is saved with the next <see cref="IVehicleRepository.SaveChangesAsync"/> or
    /// <see cref="IVehicleRepository.TrySaveChangesAsync"/>, in the same transaction as the vehicle.
    /// </summary>
    /// <param name="reservation">The reservation.</param>
    void Add(Reservation reservation);
}
