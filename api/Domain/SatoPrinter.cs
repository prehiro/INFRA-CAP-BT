namespace Api.Domain;

/// <summary>One SATO label printer in the register: its model, serial, where it stands and who owns it.</summary>
/// <remarks>
/// Transcribed from HIRO's sheet ("reff/IMG_20261207_160417.jpg"): Model | SN | Location | PIC.
/// The Model column carries the print resolution with it ("CL4NX 305dpi") because that is how the
/// sheet writes it and how the printers are told apart on the floor - splitting resolution into its
/// own column would invent a distinction nobody records.
/// </remarks>
public class SatoPrinter
{
    public int Id { get; set; }
    public string Model { get; set; } = string.Empty;

    /// <summary>Manufacturer serial, the natural key of the sheet. Unique per printer.</summary>
    public string SerialNumber { get; set; } = string.Empty;

    /// <summary>Where the printer stands, e.g. "Packing Line 1 PC 3".</summary>
    public string Location { get; set; } = string.Empty;

    /// <summary>Person in charge of the printer, as written on the sheet ("Tria", "Mey / Fandi").</summary>
    public string Pic { get; set; } = string.Empty;

    /// <summary>Date of last maintenance, or null if never maintained.</summary>
    public DateTime? LastMaintenanceDate { get; set; }

    /// <summary>Date of next scheduled maintenance (6 months after last maintenance).</summary>
    public DateTime? NextMaintenanceDate { get; set; }

    /// <summary>Completed maintenance checklist task ids as a JSON array (e.g. "[1,3,6]"), or null if never recorded.</summary>
    public string? MaintenanceChecklistJson { get; set; }

    /// <summary>Free-form notes about the printer (optional).</summary>
    public string Remarks { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
