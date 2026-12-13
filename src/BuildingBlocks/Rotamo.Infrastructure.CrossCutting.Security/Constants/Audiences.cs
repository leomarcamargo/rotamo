namespace Rotamo.Infrastructure.CrossCutting.Security.Constants;

/// <summary>The audience of each API. A caller asks for the audience of the API it is about to call.</summary>
public static class Audiences
{
    public const string AccountsApi = "rotamo-accounts-api";
    public const string FilesApi = "rotamo-files-api";
    public const string FleetApi = "rotamo-fleet-api";
    public const string RidesApi = "rotamo-rides-api";
    public const string BillingApi = "rotamo-billing-api";
    public const string PaymentsApi = "rotamo-payments-api";
}
