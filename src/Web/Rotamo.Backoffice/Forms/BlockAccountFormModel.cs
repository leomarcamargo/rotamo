using System.ComponentModel.DataAnnotations;

namespace Rotamo.Backoffice.Forms;

/// <summary>The fields of the form that blocks an account.</summary>
public sealed class BlockAccountFormModel
{
    /// <summary>Gets or sets why the account is blocked.</summary>
    [Required(ErrorMessage = "Say why the account is blocked")]
    [MaxLength(500, ErrorMessage = "The reason has at most 500 characters")]
    public string Reason { get; set; } = string.Empty;
}
