using Microsoft.AspNetCore.Authorization;

namespace Rotamo.Infrastructure.CrossCutting.Security.Requirements;

/// <summary>Requires a token that carries a scope and, optionally, was issued to one of the allowed clients.</summary>
/// <param name="Scope">The required scope.</param>
/// <param name="AllowedClients">The client ids accepted in the <c>azp</c> claim. Empty accepts any client.</param>
public sealed record ScopeRequirement(
    string Scope,
    IReadOnlyCollection<string> AllowedClients) : IAuthorizationRequirement;
