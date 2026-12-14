namespace Rotamo.Backoffice.Authentication.Services;

/// <summary>Checks the address the operator returns to after signing in, so a sign-in link cannot send them to another site.</summary>
public static class ReturnUrls
{
    /// <summary>Gives the address when it is a path of this site, and the home page otherwise.</summary>
    /// <param name="returnUrl">The address that came with the request.</param>
    /// <returns>A path that starts with a single slash.</returns>
    public static string Sanitize(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
            return "/";

        // "//host" and "/\host" are read by browsers as another site.
        var isLocalPath = returnUrl[0] == '/' &&
            (returnUrl.Length == 1 || (returnUrl[1] != '/' && returnUrl[1] != '\\'));

        return isLocalPath ? returnUrl : "/";
    }
}
