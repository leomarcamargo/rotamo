using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Rotamo.Files.Application.Services;

namespace Rotamo.Files.Application.Options;

/// <summary>
/// Checks the folders of <see cref="FilesOptions"/> when the service starts, so a typo in a format or a folder name
/// stops the service instead of refusing every upload later.
/// </summary>
public sealed partial class FilesOptionsValidator : IValidateOptions<FilesOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(
        string? name,
        FilesOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (options.Folders.Count == 0)
            failures.Add("At least one folder must be configured.");

        foreach (var (folder, policy) in options.Folders)
        {
            if (!FolderNamePattern().IsMatch(folder))
                failures.Add($"The folder '{folder}' must have 3 to 63 lower-case letters, digits or hyphens.");

            if (policy.Formats.Length == 0)
                failures.Add($"The folder '{folder}' accepts no format.");

            foreach (var format in policy.Formats.Where(format => FileFormatDetector.FindByName(format) is null))
            {
                failures.Add($"The folder '{folder}' names an unknown format '{format}'.");
            }

            if (policy.MaxBytes is < 1 or > FolderPolicyOptions.MaximumAllowedBytes)
                failures.Add($"The folder '{folder}' must have a size limit from 1 to {FolderPolicyOptions.MaximumAllowedBytes} bytes.");

            if (policy.Writers.Length == 0)
                failures.Add($"The folder '{folder}' has no client that may write to it.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9-]{1,61}[a-z0-9]$")]
    private static partial Regex FolderNamePattern();
}
