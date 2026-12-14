namespace Rotamo.Backoffice.Authentication.Constants;

/// <summary>The claim types the back office adds to the principal of a signed-in operator.</summary>
public static class SessionClaimTypes
{
    /// <summary>
    /// The key of the session in the token store. It is random and is not the <c>sub</c> of the operator, so two
    /// sessions of the same operator never share or overwrite tokens.
    /// </summary>
    public const string SessionKey = "rotamo:session_key";
}
