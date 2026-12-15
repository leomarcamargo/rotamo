namespace Rotamo.Infrastructure.CrossCutting.Messaging.Configurations;

/// <summary>
/// The schema of the messaging tables. It is fixed, and apart from the <c>domain</c> schema of the business tables, so
/// the technical tables of every service sit in the same place.
/// </summary>
internal static class MessagingSchema
{
    /// <summary>The name of the schema.</summary>
    public const string Name = "messaging";
}
