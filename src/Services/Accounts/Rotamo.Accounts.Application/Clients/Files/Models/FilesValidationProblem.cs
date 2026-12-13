namespace Rotamo.Accounts.Application.Clients.Files.Models;

/// <summary>The validation errors that Files returns with a 400, by field.</summary>
/// <param name="Errors">The messages of each field.</param>
public sealed record FilesValidationProblem(IReadOnlyDictionary<string, string[]>? Errors);
