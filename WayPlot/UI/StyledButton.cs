using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WayPlot.UI;

/// <summary>
/// The one button styling implementation. Designer buttons are styled through ButtonStyle,
/// which delegates here; code-created buttons can use this class directly. Availability is
/// applied through the existing ButtonAvailability record, so role/state decisions stay in
/// presenters and permission code.
/// </summary>
public sealed class StyledButton : Button
{
    private bool _primary = true;
    private ToolTip? _ownToolTip;

    public StyledButton() => ApplyCore(this, _primary);

    [DefaultValue(true)]
    public bool Primary
    {
        get => _primary;
        set
        {
            if (_primary == value) return;
            _primary = value;
            ApplyCore(this, value);
        }
    }

    /// <summary>Applies one availability decision to this button, including the disabled reason tooltip.</summary>
    public void ApplyAvailability(ButtonAvailability availability, ToolTip? toolTip = null)
    {
        toolTip ??= _ownToolTip ??= new ToolTip();
        ApplyAvailabilityCore([availability], toolTip);
    }

    internal static void ApplyCore(Button button, bool primary)
    {
        ArgumentNullException.ThrowIfNull(button);

        var height = button.LogicalToDeviceUnits(Theme.ControlHeight);
        var pad = button.LogicalToDeviceUnits(Theme.SpaceMd);

        button.FlatStyle = FlatStyle.Flat;
        button.Font = Theme.BodyBold;
        button.UseVisualStyleBackColor = false;
        button.BackColor = primary ? Theme.Primary : Theme.Surface;
        button.ForeColor = primary ? Color.White : Theme.Primary;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? Theme.Primary : Theme.Border;
        button.FlatAppearance.MouseOverBackColor = primary ? Theme.PrimaryDark : Theme.PrimaryTint;
        button.FlatAppearance.MouseDownBackColor = primary ? Theme.PrimaryDark : Theme.PrimaryTint;

        // Designer buttons start at a fixed width; growing to text + padding avoids clipping it.
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(0, height);
        button.Padding = new Padding(pad, 0, pad, 0);
        button.Cursor = Cursors.Hand;
    }

    internal static void ApplyAvailabilityCore(IEnumerable<ButtonAvailability> controls, ToolTip toolTip)
    {
        ArgumentNullException.ThrowIfNull(controls);
        ArgumentNullException.ThrowIfNull(toolTip);

        foreach (var control in controls)
        {
            var button = control.Button;
            ApplyCore(button, control.Primary);
            button.Visible = control.Visible;
            button.Enabled = control.Visible && control.Enabled;

            if (!button.Enabled)
            {
                button.BackColor = Theme.DisabledBack;
                button.ForeColor = Theme.DisabledText;
                button.Cursor = Cursors.Default;
                button.FlatAppearance.BorderColor = Theme.Border;
                button.FlatAppearance.MouseOverBackColor = Theme.DisabledBack;
                button.FlatAppearance.MouseDownBackColor = Theme.DisabledBack;

                // A disabled button receives no mouse events, so the parent shows the reason.
                var reason = control.Visible ? control.DisabledReason ?? "Unavailable." : null;
                toolTip.SetToolTip(button, string.Empty);
                if (button.Parent is { } parent)
                    DisabledToolTipTrackers.GetValue(parent, key => new DisabledButtonToolTipTracker(key, toolTip))
                        .SetReason(button, reason);
            }
            else
            {
                button.Cursor = Cursors.Hand;
                toolTip.SetToolTip(button, string.Empty);
                if (button.Parent is { } parent)
                    DisabledToolTipTrackers.GetValue(parent, key => new DisabledButtonToolTipTracker(key, toolTip))
                        .SetReason(button, null);
            }
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ownToolTip?.Dispose();
            _ownToolTip = null;
        }
        base.Dispose(disposing);
    }

    private static readonly ConditionalWeakTable<Control, DisabledButtonToolTipTracker> DisabledToolTipTrackers = new();

    private sealed class DisabledButtonToolTipTracker
    {
        private readonly Control _parent;
        private readonly ToolTip _toolTip;
        private readonly Dictionary<Button, string> _reasons = [];
        private Button? _hoveredButton;

        public DisabledButtonToolTipTracker(Control parent, ToolTip toolTip)
        {
            _parent = parent;
            _toolTip = toolTip;
            _parent.MouseMove += OnParentMouseMove;
            _parent.MouseLeave += OnParentMouseLeave;
        }

        public void SetReason(Button button, string? reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
                _reasons.Remove(button);
            else
                _reasons[button] = reason;

            if (_hoveredButton == button)
            {
                _toolTip.Hide(_parent);
                _hoveredButton = null;
            }
        }

        private void OnParentMouseMove(object? sender, MouseEventArgs e)
        {
            var child = _parent.GetChildAtPoint(e.Location, GetChildAtPointSkip.None);
            if (child is Button button && !button.Enabled && _reasons.TryGetValue(button, out var reason))
            {
                if (_hoveredButton != button)
                {
                    var offset = _parent.LogicalToDeviceUnits(Theme.SpaceMd);
                    _toolTip.Show(reason, _parent, e.X + offset, e.Y + offset, 5000);
                    _hoveredButton = button;
                }
                return;
            }

            if (_hoveredButton is not null)
            {
                _toolTip.Hide(_parent);
                _hoveredButton = null;
            }
        }

        private void OnParentMouseLeave(object? sender, EventArgs e)
        {
            _toolTip.Hide(_parent);
            _hoveredButton = null;
        }
    }
}
