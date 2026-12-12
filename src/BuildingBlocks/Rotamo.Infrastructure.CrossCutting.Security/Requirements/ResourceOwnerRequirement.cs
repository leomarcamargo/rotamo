using Microsoft.AspNetCore.Authorization;

namespace Rotamo.Infrastructure.CrossCutting.Security.Requirements;

/// <summary>Requires that the user is the owner of the resource, or an administrator.</summary>
public sealed class ResourceOwnerRequirement : IAuthorizationRequirement;
