using System.ComponentModel.DataAnnotations;

namespace Rotamo.Backoffice.Forms;

/// <summary>The fields of the form that registers or changes a vehicle.</summary>
public sealed class VehicleFormModel
{
    /// <summary>Gets or sets the license plate.</summary>
    [Required(ErrorMessage = "The plate is required")]
    [MaxLength(15, ErrorMessage = "The plate has at most 15 characters")]
    public string Plate { get; set; } = string.Empty;

    /// <summary>Gets or sets the model.</summary>
    [Required(ErrorMessage = "The model is required")]
    [MaxLength(100, ErrorMessage = "The model has at most 100 characters")]
    public string Model { get; set; } = string.Empty;

    /// <summary>Gets or sets the class of the vehicle.</summary>
    [Required(ErrorMessage = "Choose a category")]
    public string Category { get; set; } = string.Empty;

    /// <summary>Gets or sets what moves the vehicle.</summary>
    [Required(ErrorMessage = "Choose an energy type")]
    public string EnergyType { get; set; } = string.Empty;
}
