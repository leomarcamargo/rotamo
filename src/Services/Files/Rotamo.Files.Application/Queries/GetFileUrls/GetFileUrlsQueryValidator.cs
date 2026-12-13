using FluentValidation;

namespace Rotamo.Files.Application.Queries.GetFileUrls;

/// <summary>The input rules of <see cref="GetFileUrlsQuery"/>.</summary>
public sealed class GetFileUrlsQueryValidator : AbstractValidator<GetFileUrlsQuery>
{
    /// <summary>How many files one call may ask for.</summary>
    public const int MaximumFiles = 100;

    /// <summary>Declares the rules.</summary>
    public GetFileUrlsQueryValidator()
    {
        RuleFor(query => query.FileIds)
            .NotNull()
            .Must(fileIds => fileIds is { Count: > 0 and <= MaximumFiles })
            .WithMessage($"Ask for 1 to {MaximumFiles} files");
        RuleForEach(query => query.FileIds).NotEmpty();
        RuleFor(query => query.ClientId).NotEmpty();
    }
}
