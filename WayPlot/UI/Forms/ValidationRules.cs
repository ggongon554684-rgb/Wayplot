namespace WayPlot.UI.Forms;

/// <summary>
/// Pure validation rules shared by FieldRow and ReasonDialog. No control is created here, so
/// the logic can be tested without a display.
/// </summary>
public static class ValidationRules
{
    /// <summary>A required value must contain something other than whitespace.</summary>
    public static bool IsSatisfied(bool required, string? value) =>
        !required || !string.IsNullOrWhiteSpace(value);
}
