using FluentValidation;

namespace Rotamo.Files.Application.Queries.GetFile;

/// <summary>The input rules of <see cref="GetFileQuery"/>.</summary>
public sealed class GetFileQueryValidator : AbstractValidator<GetFileQuery>
{
    /// <summary>Declares the rules.</summary>
    public GetFileQueryValidator()
    {
        RuleFor(query => query.FileId).NotEmpty();
        RuleFor(query => query.ClientId).NotEmpty();
    }
}
