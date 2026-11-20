using System.Text.RegularExpressions;

namespace WayPlot.UI;

public readonly record struct ButtonAvailability(
    Button Button,
    bool Visible,
    bool Enabled,
    string? DisabledReason,
    bool Primary);

/// <summary>
/// Kept for every existing call site. Styling now lives in StyledButton so there is only one
/// button-styling implementation; these public signatures behave exactly as before.
/// </summary>
public static class ButtonStyle
{
    public static void Apply(Button button, bool primary = true) => StyledButton.ApplyCore(button, primary);

    public static void ApplyAvailability(IEnumerable<ButtonAvailability> controls, ToolTip toolTip) =>
        StyledButton.ApplyAvailabilityCore(controls, toolTip);
}

/// <summary>Turns enum names such as PhoneCall into words for screens ("Phone call").</summary>
public static class EnumText
{
    public static string Pretty(Enum value)
    {
        var text = Regex.Replace(value.ToString(), "(?<=[a-z0-9])(?=[A-Z])", " ");
        return text.Length < 2 ? text : text[0] + text[1..].ToLowerInvariant();
    }
}
