using Rotamo.Accounts.Application.Dtos;
using Rotamo.Accounts.Domain.Entities;

namespace Rotamo.Accounts.Application.Mappings;

/// <summary>Maps documents to what the use cases return.</summary>
internal static class DocumentMappingExtensions
{
    private const int VisibleDigits = 3;

    /// <summary>Maps a document.</summary>
    /// <param name="document">The document, with its parameters loaded.</param>
    /// <param name="scanUrl">The signed URL of the scan, or <see langword="null"/> when there is none.</param>
    /// <returns>The DTO.</returns>
    public static DocumentDto ToDto(
        this Document document,
        Uri? scanUrl) =>
        new(
            document.Id,
            document.Type,
            MaskNumber(document.Number),
            document.Parameters.ToDictionary(parameter => parameter.Key, parameter => parameter.Value),
            document.FileId is not null,
            scanUrl,
            document.IsCurrent,
            document.SubmittedAt);

    private static string MaskNumber(string number)
    {
        var hidden = Math.Max(0, number.Length - VisibleDigits);
        return string.Concat(new string('*', hidden), number.AsSpan(hidden));
    }
}
