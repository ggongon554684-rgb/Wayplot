using System.ComponentModel;
using System.Windows.Forms;

namespace WayPlot.UI;

/// <summary>Plain data for one navigation item. No domain type is referenced.</summary>
public sealed record NavItem(
    string Key,
    string Title,
    string? Glyph,
    NavSection Section,
    int Order,
    ModuleVisibility State,
    string? Reason);

/// <summary>A non-empty navigation section in canonical order.</summary>
public sealed record NavGroup(NavSection Section, IReadOnlyList<NavItem> Items);

/// <summary>
/// Reusable left navigation. It renders only the groups and items supplied to SetItems; muted
/// items keep their tooltip reason and cannot raise SelectedKeyChanged.
/// </summary>
public sealed class NavSidebar : UserControl
{
    private static readonly NavSection[] SectionOrder =
    [
        NavSection.Main, NavSection.Intelligence, NavSection.Actions, NavSection.Branches, NavSection.Admin
    ];

    private readonly TableLayoutPanel _root = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        RowCount = 3,
        BackColor = Theme.PrimaryDark
    };
    private readonly Label _wordmark = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = Theme.Title,
        ForeColor = Color.White,
        Text = "WayPlot",
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly Label _subtitle = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = Theme.Small,
        ForeColor = Theme.PrimaryTint,
        TextAlign = ContentAlignment.MiddleLeft,
        Visible = false
    };
    private readonly TableLayoutPanel _groups = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        AutoSize = true,
        BackColor = Theme.PrimaryDark,
        AutoScroll = true
    };
    private readonly ToolTip _tip = new();
    private readonly List<NavButton> _buttons = [];
    private int _focusIndex = -1;
    private string? _selectedKey;
    private string _subtitleText = string.Empty;

    public NavSidebar()
    {
        Dock = DockStyle.Fill;
        BackColor = Theme.PrimaryDark;
        ForeColor = Color.White;
        Font = Theme.Nav;
        TabStop = true;

        var pad = LogicalToDeviceUnits(Theme.SpaceMd);
        _wordmark.Margin = new Padding(pad, pad, pad, 0);
        _subtitle.Margin = new Padding(pad, 0, pad, pad);
        _groups.Margin = Padding.Empty;
        _groups.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _root.Controls.Add(_wordmark, 0, 0);
        _root.Controls.Add(_subtitle, 0, 1);
        _root.Controls.Add(_groups, 0, 2);
        Controls.Add(_root);
    }

    public event EventHandler? SelectedKeyChanged;

    public string? SelectedKey => _selectedKey;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Subtitle
    {
        get => _subtitleText;
        set
        {
            _subtitleText = value ?? string.Empty;
            _subtitle.Text = _subtitleText;
            _subtitle.Visible = !string.IsNullOrWhiteSpace(_subtitleText);
        }
    }

    /// <summary>Filters hidden items and returns only non-empty sections in canonical order.</summary>
    public static IReadOnlyList<NavGroup> BuildGroups(IEnumerable<NavItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        var visible = items.Where(item => item.State != ModuleVisibility.Hidden).ToArray();
        return SectionOrder
            .Select(section => new NavGroup(
                section,
                visible.Where(item => item.Section == section).OrderBy(item => item.Order).ToArray()))
            .Where(group => group.Items.Count > 0)
            .ToArray();
    }

    /// <summary>Rebuilds the sidebar from data and selects the first visible item when needed.</summary>
    public void SetItems(IEnumerable<NavItem> items, string? selectedKey = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        foreach (var old in _groups.Controls.Cast<Control>().ToList())
        {
            _groups.Controls.Remove(old);
            old.Dispose();
        }
        _groups.Controls.Clear();
        _groups.RowStyles.Clear();
        _groups.RowCount = 0;
        _buttons.Clear();
        _focusIndex = -1;

        var pad = LogicalToDeviceUnits(Theme.SpaceMd);
        var accentWidth = LogicalToDeviceUnits(4);
        var row = 0;

        foreach (var group in BuildGroups(items))
        {
            var header = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = Theme.SmallBold,
                ForeColor = Theme.PrimaryTint,
                Text = group.Section.ToString(),
                Margin = new Padding(pad, pad, pad, Theme.SpaceXs),
                TextAlign = ContentAlignment.MiddleLeft
            };
            _groups.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _groups.RowCount++;
            _groups.Controls.Add(header, 0, row++);

            foreach (var item in group.Items)
            {
                var button = new StyledButton
                {
                    Text = item.Title,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = Theme.Nav,
                    Dock = DockStyle.Fill,
                    Margin = Padding.Empty,
                    Padding = new Padding(pad + accentWidth, 0, pad, 0),
                    TabStop = item.State == ModuleVisibility.Visible
                };
                var accent = new Panel
                {
                    Dock = DockStyle.Left,
                    Width = accentWidth,
                    BackColor = Theme.Accent,
                    Visible = false
                };
                var cell = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Theme.PrimaryDark,
                    Margin = Padding.Empty,
                    Padding = Padding.Empty
                };
                cell.Controls.Add(button);
                cell.Controls.Add(accent);

                _groups.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.NavItemHeight)));
                _groups.RowCount++;
                _groups.Controls.Add(cell, 0, row++);
                _buttons.Add(new NavButton(item, cell, accent, button));

                button.Click += (_, _) => SelectKey(item.Key);
                button.GotFocus += (_, _) =>
                {
                    if (button.Enabled) button.FlatAppearance.BorderColor = Theme.Accent;
                };
                button.LostFocus += (_, _) =>
                {
                    if (button.Enabled) button.FlatAppearance.BorderColor = Theme.PrimaryDark;
                };
            }
        }

        ButtonStyle.ApplyAvailability(
            _buttons.Select(entry =>
                new ButtonAvailability(
                    entry.Button,
                    true,
                    entry.Item.State == ModuleVisibility.Visible,
                    entry.Item.Reason,
                    false)),
            _tip);

        SelectKey(selectedKey ?? _buttons.FirstOrDefault(entry => entry.Item.State == ModuleVisibility.Visible)?.Item.Key);
    }

    /// <summary>Selects a visible item. Muted and hidden keys are ignored.</summary>
    public void SelectKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return;
        var target = _buttons.FirstOrDefault(entry =>
            entry.Item.Key == key && entry.Item.State == ModuleVisibility.Visible);
        if (target is null) return;

        var changed = _selectedKey != key;
        _selectedKey = key;
        ApplySelection();
        if (changed) SelectedKeyChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Up)
        {
            MoveFocus(-1);
            return true;
        }
        if (keyData == Keys.Down)
        {
            MoveFocus(1);
            return true;
        }
        if (keyData == Keys.Enter && _focusIndex >= 0)
        {
            _buttons[_focusIndex].Button.PerformClick();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _tip.Dispose();
        base.Dispose(disposing);
    }

    private void ApplySelection()
    {
        for (var index = 0; index < _buttons.Count; index++)
        {
            var entry = _buttons[index];
            var active = entry.Item.Key == _selectedKey;
            entry.Accent.Visible = active;
            if (entry.Item.State != ModuleVisibility.Visible) continue;

            entry.Button.BackColor = active ? Theme.Primary : Theme.PrimaryDark;
            entry.Button.ForeColor = Color.White;
            entry.Button.FlatAppearance.BorderColor = active ? Theme.Accent : Theme.PrimaryDark;
            entry.Button.FlatAppearance.MouseOverBackColor = Theme.Primary;
            entry.Button.FlatAppearance.MouseDownBackColor = Theme.PrimaryDark;
            if (active) _focusIndex = index;
        }
    }

    private void MoveFocus(int delta)
    {
        var enabled = Enumerable.Range(0, _buttons.Count)
            .Where(index => _buttons[index].Item.State == ModuleVisibility.Visible)
            .ToArray();
        if (enabled.Length == 0) return;

        var position = Array.IndexOf(enabled, _focusIndex);
        var next = position < 0
            ? 0
            : (position + (delta > 0 ? 1 : -1) + enabled.Length) % enabled.Length;
        _focusIndex = enabled[next];
        _buttons[_focusIndex].Button.Focus();
    }

    private sealed record NavButton(NavItem Item, Panel Cell, Panel Accent, StyledButton Button);
}
