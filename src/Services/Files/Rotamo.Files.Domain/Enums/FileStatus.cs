namespace Rotamo.Files.Domain.Enums;

/// <summary>Where a stored file is in its life.</summary>
public enum FileStatus
{
    /// <summary>The file was uploaded and its owner has not confirmed it yet. It expires if nobody does.</summary>
    Pending,

    /// <summary>The owner confirmed the file, so it stays until somebody deletes it.</summary>
    Active,

    /// <summary>The file and its blob were deleted. The row stays as a record.</summary>
    Deleted,
}
