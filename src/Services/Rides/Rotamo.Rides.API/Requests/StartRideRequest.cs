namespace Rotamo.Rides.API.Requests;

/// <summary>The body of the request to start a ride. The account is the <c>sub</c> claim of the token.</summary>
/// <param name="VehicleId">The vehicle to ride.</param>
public sealed record StartRideRequest(Guid VehicleId);
