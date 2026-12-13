namespace Rotamo.Infrastructure.CrossCutting.Security.Constants;

/// <summary>The permission scopes granted between services (ADR 0017). A scope is named <c>api.resource.action</c>.</summary>
public static class Scopes
{
    public const string FleetReservationsWrite = "fleet.reservations.write";
    public const string FleetTelemetryRead = "fleet.telemetry.read";
    public const string FleetTelemetryIngest = "fleet.telemetry.ingest";
    public const string AccountsPaymentMethodsRead = "accounts.payment-methods.read";
    public const string AccountsContactsRead = "accounts.contacts.read";
    public const string AccountsStatusRead = "accounts.status.read";
    public const string FilesWrite = "files.write";
    public const string FilesRead = "files.read";
    public const string FilesDelete = "files.delete";
    public const string PaymentsWebhooksWrite = "payments.webhooks.write";
}
