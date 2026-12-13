namespace Rotamo.Domain.Core.Exceptions;

/// <summary>
/// A service that the operation cannot go on without did not answer. The operation is refused instead of guessing the
/// answer, and the caller may try again later.
/// </summary>
/// <param name="message">What was unavailable. It is returned to the caller.</param>
/// <param name="innerException">The failure of the call, when there is one.</param>
public sealed class DependencyUnavailableException(
    string message,
    Exception? innerException = null) : Exception(message, innerException);
