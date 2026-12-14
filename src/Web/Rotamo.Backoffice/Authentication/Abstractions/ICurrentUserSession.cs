namespace Rotamo.Backoffice.Authentication.Abstractions;

/// <summary>The session of the operator whose circuit this is. One instance lives as long as the circuit.</summary>
public interface ICurrentUserSession
{
    /// <summary>Gets or sets the key of the session in the token store, or <see langword="null"/> before the circuit knows it.</summary>
    string? SessionKey { get; set; }
}
