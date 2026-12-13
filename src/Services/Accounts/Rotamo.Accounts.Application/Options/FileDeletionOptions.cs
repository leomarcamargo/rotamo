using System.ComponentModel.DataAnnotations;

namespace Rotamo.Accounts.Application.Options;

/// <summary>The settings of the retry of the files that could not be deleted in the Files service.</summary>
public sealed class FileDeletionOptions
{
    /// <summary>The configuration section that binds to this class.</summary>
    public const string SectionName = "FileDeletions";

    /// <summary>How often the retry runs.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "7.00:00:00")]
    public TimeSpan RetryInterval { get; init; } = TimeSpan.FromMinutes(15);

    /// <summary>How many files one run deletes at most.</summary>
    [Range(1, 1000)]
    public int BatchSize { get; init; } = 100;
}
