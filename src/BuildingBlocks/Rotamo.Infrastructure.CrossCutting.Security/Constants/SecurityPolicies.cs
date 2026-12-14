namespace Rotamo.Infrastructure.CrossCutting.Security.Constants;

/// <summary>The names of the policies registered by <c>AddRotamoAuthorization</c>. A scope policy is named after its scope.</summary>
public static class SecurityPolicies
{
    /// <summary>A signed-in user with the <c>account</c> role.</summary>
    public const string Account = "account";

    /// <summary>A signed-in user with the <c>fleet-operator</c> or <c>admin</c> role.</summary>
    public const string Operator = "operator";

    /// <summary>A user who owns the resource, or an administrator. Used with a resource owner id.</summary>
    public const string ResourceOwner = "resource-owner";
}
