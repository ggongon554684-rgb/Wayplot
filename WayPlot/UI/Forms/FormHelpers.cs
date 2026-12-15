using System.Text.RegularExpressions;
using WayPlot.UI.Controls;

namespace WayPlot.UI.Forms;

/// <summary>One availability decision. The bool constructor is kept for every existing caller;
/// the ButtonKind constructor lets a view keep Danger/Link styling without raw colour overrides.</summary>
public readonly record struct ButtonAvailability
{
    public ButtonAvailability(Button button, bool visible, bool enabled, string? disabledReason, bool Primary)
        : this(button, visible, enabled, disabledReason,
            Primary ? ButtonKind.Primary : ButtonKind.Secondary)
    {
    }

    public ButtonAvailability(Button button, bool visible, bool enabled, string? disabledReason, ButtonKind kind)
    {
        Button = button;
        Visible = visible;
        Enabled = enabled;
        DisabledReason = disabledReason;
        Kind = kind;
    }

    public Button Button { get; }
    public bool Visible { get; }
    public bool Enabled { get; }
    public string? DisabledReason { get; }
    public ButtonKind Kind { get; }
    public bool Primary => Kind == ButtonKind.Primary;
}

/// <summary>
/// Kept for every existing call site. Styling now lives in StyledButton so there is only one
/// button-styling implementation; these public signatures behave exactly as before.
/// </summary>
public static class ButtonStyle
{
    public static void Apply(Button button, bool primary = true) => StyledButton.ApplyCore(button, primary);

    /// <summary>Applies a full kind so Danger and Link keep their palette through designer paths.</summary>
    public static void Apply(Button button, ButtonKind kind) => StyledButton.ApplyCore(button, kind);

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
