namespace Rotamo.Infrastructure.CrossCutting.Security.Constants;

/// <summary>The client ids of the services, which appear in the <c>azp</c> claim of their tokens.</summary>
public static class ClientIds
{
    public const string Accounts = "rotamo-accounts";
    public const string Fleet = "rotamo-fleet";
    public const string Rides = "rotamo-rides";
    public const string Payments = "rotamo-payments";
    public const string Notifications = "rotamo-notifications";
}
