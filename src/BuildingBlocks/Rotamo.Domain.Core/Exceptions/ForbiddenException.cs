namespace Rotamo.Domain.Core.Exceptions;

/// <summary>The caller is known but may not do this, for a reason that is not a role or a scope, such as a blocked account.</summary>
/// <param name="message">Why it was refused. It is returned to the caller.</param>
public sealed class ForbiddenException(string message) : Exception(message);
