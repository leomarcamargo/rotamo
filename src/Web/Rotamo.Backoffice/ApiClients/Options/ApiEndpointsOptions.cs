using System.ComponentModel.DataAnnotations;

namespace Rotamo.Backoffice.ApiClients.Options;

/// <summary>
/// The addresses of the APIs the back office calls, read from the <c>Apis</c> section. A name such as
/// <c>http://fleet</c> is resolved by service discovery.
/// </summary>
public sealed class ApiEndpointsOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Apis";

    /// <summary>Gets or sets the address of the Fleet API.</summary>
    [Required]
    [Url]
    public string Fleet { get; set; } = "http://fleet";

    /// <summary>Gets or sets the address of the Accounts API.</summary>
    [Required]
    [Url]
    public string Accounts { get; set; } = "http://accounts";
}
