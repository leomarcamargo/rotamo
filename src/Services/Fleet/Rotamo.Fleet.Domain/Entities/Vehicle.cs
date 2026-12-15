using Rotamo.Domain.Core.Abstractions;
using Rotamo.Domain.Core.Entities;
using Rotamo.Domain.Core.Exceptions;
using Rotamo.Fleet.Domain.Enums;

namespace Rotamo.Fleet.Domain.Entities;

/// <summary>A vehicle of the fleet.</summary>
public sealed class Vehicle : AuditableEntity, IVersioned
{
    // Used by Entity Framework.
    private Vehicle()
    {
    }

    /// <summary>The identifier.</summary>
    public Guid Id { get; private set; }

    /// <summary>The license plate, unique in the fleet.</summary>
    public string Plate { get; private set; } = string.Empty;

    /// <summary>The model.</summary>
    public string Model { get; private set; } = string.Empty;

    /// <summary>The class of the vehicle.</summary>
    public VehicleCategory Category { get; private set; }

    /// <summary>What moves the vehicle.</summary>
    public EnergyType EnergyType { get; private set; }

    /// <summary>The current state.</summary>
    public VehicleStatus Status { get; private set; }

    /// <summary>The ride that holds the vehicle, while it is reserved or in a ride.</summary>
    public Guid? RideId { get; private set; }

    /// <summary>When the reservation expires, while the vehicle is reserved.</summary>
    public DateTimeOffset? ReservedUntil { get; private set; }

    /// <summary>The photo in the Files service, or <see langword="null"/> when the vehicle has none.</summary>
    public Guid? PhotoFileId { get; private set; }

    /// <summary>
    /// The number of changes of the state of the vehicle, from 1 at the creation. It travels with the events of the
    /// vehicle, so a consumer can drop a message that arrives after a newer one.
    /// </summary>
    public long Version { get; private set; }

    /// <inheritdoc />
    public byte[] RowVersion { get; private set; } = [];

    /// <summary>Creates an available vehicle.</summary>
    /// <param name="plate">The license plate.</param>
    /// <param name="model">The model.</param>
    /// <param name="category">The class of the vehicle.</param>
    /// <param name="energyType">What moves the vehicle.</param>
    /// <returns>The new vehicle.</returns>
    public static Vehicle Create(
        string plate,
        string model,
        VehicleCategory category,
        EnergyType energyType)
    {
        EnsureRegistrationData(plate, model, category, energyType);

        return new Vehicle
        {
            Id = Guid.CreateVersion7(),
            Plate = plate,
            Model = model,
            Category = category,
            EnergyType = energyType,
            Status = VehicleStatus.Available,
            Version = 1,
        };
    }

    /// <summary>Changes the registration data. The status does not matter and does not change.</summary>
    /// <param name="plate">The license plate.</param>
    /// <param name="model">The model.</param>
    /// <param name="category">The class of the vehicle.</param>
    /// <param name="energyType">What moves the vehicle.</param>
    public void Update(
        string plate,
        string model,
        VehicleCategory category,
        EnergyType energyType)
    {
        EnsureRegistrationData(plate, model, category, energyType);

        Plate = plate;
        Model = model;
        Category = category;
        EnergyType = energyType;
    }

    /// <summary>Points the vehicle at a new photo.</summary>
    /// <param name="fileId">The file in the Files service.</param>
    /// <returns>The previous photo, which the caller has to delete, or <see langword="null"/>.</returns>
    public Guid? ReplacePhoto(Guid fileId)
    {
        if (fileId == Guid.Empty)
            throw new ArgumentException("A photo needs a file.", nameof(fileId));

        var previous = PhotoFileId;
        PhotoFileId = fileId;

        return previous;
    }

    /// <summary>Removes the photo of the vehicle.</summary>
    /// <returns>The photo that was removed, which the caller has to delete, or <see langword="null"/>.</returns>
    public Guid? RemovePhoto()
    {
        var previous = PhotoFileId;
        PhotoFileId = null;

        return previous;
    }

    /// <summary>Holds an available vehicle for a ride.</summary>
    /// <param name="rideId">The ride that gets the vehicle.</param>
    /// <param name="until">When the reservation expires.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <returns>The record of the reservation.</returns>
    /// <exception cref="BusinessException">The vehicle is not available.</exception>
    public Reservation Reserve(
        Guid rideId,
        DateTimeOffset until,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (rideId == Guid.Empty)
            throw new ArgumentException("A reservation needs a ride.", nameof(rideId));

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(until, timeProvider.GetUtcNow());

        if (Status != VehicleStatus.Available)
            throw Refused("be reserved");

        Status = VehicleStatus.Reserved;
        RideId = rideId;
        ReservedUntil = until;
        Version++;

        return Reservation.Create(rideId, Id, until);
    }

    /// <summary>Starts the ride of a reserved vehicle.</summary>
    /// <param name="rideId">The ride that holds the vehicle.</param>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="BusinessException">
    /// The vehicle is not reserved, is reserved for another ride or the reservation expired.
    /// </exception>
    public void ConfirmRide(
        Guid rideId,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        if (Status != VehicleStatus.Reserved)
            throw Refused("start a ride");

        EnsureHeldBy(rideId);

        var now = timeProvider.GetUtcNow();
        if (ReservedUntil <= now)
            throw new BusinessException($"The reservation of vehicle '{Id}' for ride '{rideId}' expired");

        Status = VehicleStatus.InRide;
        ReservedUntil = null;
        Version++;
    }

    /// <summary>Frees a vehicle that is reserved or in a ride.</summary>
    /// <param name="rideId">The ride that holds the vehicle.</param>
    /// <exception cref="BusinessException">
    /// The vehicle is neither reserved nor in a ride, or another ride holds it.
    /// </exception>
    public void Release(Guid rideId)
    {
        if (Status is not (VehicleStatus.Reserved or VehicleStatus.InRide))
            throw Refused("be released");

        EnsureHeldBy(rideId);

        Status = VehicleStatus.Available;
        RideId = null;
        ReservedUntil = null;
        Version++;
    }

    /// <summary>Takes a vehicle that no ride holds out for maintenance.</summary>
    /// <exception cref="BusinessException">The vehicle is neither available nor unavailable.</exception>
    public void PutInMaintenance()
    {
        if (Status is not (VehicleStatus.Available or VehicleStatus.Unavailable))
            throw Refused("be put in maintenance");

        Status = VehicleStatus.Maintenance;
        Version++;
    }

    /// <summary>Stops offering an available vehicle to users.</summary>
    /// <exception cref="BusinessException">The vehicle is not available.</exception>
    public void MarkUnavailable()
    {
        if (Status != VehicleStatus.Available)
            throw Refused("be marked as unavailable");

        Status = VehicleStatus.Unavailable;
        Version++;
    }

    /// <summary>Offers a vehicle again after maintenance or unavailability.</summary>
    /// <exception cref="BusinessException">The vehicle is neither in maintenance nor unavailable.</exception>
    public void Activate()
    {
        if (Status is not (VehicleStatus.Maintenance or VehicleStatus.Unavailable))
            throw Refused("be activated");

        Status = VehicleStatus.Available;
        Version++;
    }

    private static void EnsureRegistrationData(
        string plate,
        string model,
        VehicleCategory category,
        EnergyType energyType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(plate);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);

        if (!Enum.IsDefined(category))
            throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown category.");

        if (!Enum.IsDefined(energyType))
            throw new ArgumentOutOfRangeException(nameof(energyType), energyType, "Unknown energy type.");
    }

    private void EnsureHeldBy(Guid rideId)
    {
        if (RideId != rideId)
            throw new BusinessException($"Vehicle '{Id}' is not held by ride '{rideId}'");
    }

    private BusinessException Refused(string action) =>
        new($"Vehicle '{Id}' cannot {action} while its status is {Status}");
}
