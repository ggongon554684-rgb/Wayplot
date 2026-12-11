using System.ComponentModel;
using System.Windows.Forms;
using WayPlot.UI.Access;

namespace WayPlot.UI.Controls;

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
/// items keep their tooltip reason and cannot raise SelectedKeyChanged. Hidden items are not
/// rendered. Nav items are a FIXED height and never grow; a spacer row absorbs the leftover.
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
        BackColor = Theme.Navy
    };
    private readonly Label _wordmark = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = Theme.Title,
        ForeColor = Theme.OnDark,
        Text = "WayPlot",
        TextAlign = ContentAlignment.MiddleLeft,
        UseMnemonic = false
    };
    private readonly Label _subtitle = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = Theme.Small,
        ForeColor = Theme.SidebarTextMuted,
        TextAlign = ContentAlignment.MiddleLeft,
        UseMnemonic = false,
        Visible = false
    };
    private readonly TableLayoutPanel _groups = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 1,
        BackColor = Theme.Navy,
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
        Width = LogicalToDeviceUnits(Theme.SidebarWidth);
        BackColor = Theme.Navy;
        ForeColor = Theme.SidebarText;
        Font = Theme.Nav;
        TabStop = true;

        var inset = LogicalToDeviceUnits(Theme.SpaceMd);
        var textLeft = LogicalToDeviceUnits(Theme.SpaceMd + Theme.SpaceLg);
        _wordmark.Margin = new Padding(textLeft, inset, inset, 0);
        _subtitle.Margin = new Padding(textLeft, 0, inset, inset);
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

        var inset = LogicalToDeviceUnits(Theme.SpaceMd);
        var textPad = LogicalToDeviceUnits(Theme.SpaceLg);
        var textLeft = LogicalToDeviceUnits(Theme.SpaceMd + Theme.SpaceLg);
        var row = 0;

        foreach (var group in BuildGroups(items))
        {
            var header = new Label
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                Font = Theme.SmallBold,
                ForeColor = Theme.SidebarTextMuted,
                Text = group.Section.ToString().ToUpperInvariant(),
                Margin = new Padding(textLeft, inset, inset, Theme.SpaceXs),
                TextAlign = ContentAlignment.MiddleLeft,
                UseMnemonic = false
            };
            _groups.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _groups.RowCount++;
            _groups.Controls.Add(header, 0, row++);

            foreach (var item in group.Items)
            {
                var visible = item.State == ModuleVisibility.Visible;
                var button = new StyledButton
                {
                    Text = item.Title,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Font = Theme.Nav,
                    Dock = DockStyle.Fill,
                    Margin = Padding.Empty,
                    Padding = new Padding(textPad, 0, textPad, 0),
                    TabStop = visible,
                    Enabled = visible,
                    BackColor = Theme.Navy,
                    ForeColor = visible ? Theme.SidebarText : Theme.SidebarTextMuted,
                    UseMnemonic = false
                };
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = Theme.SidebarActive;
                button.FlatAppearance.MouseDownBackColor = Theme.SidebarActive;

                // The cell is inset 12 px from both sidebar edges; the active pill is the
                // StyledButton inside it (Theme.ButtonRadius 10), so it never touches an edge.
                var cell = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Theme.Navy,
                    Margin = new Padding(inset, 0, inset, 0),
                    Padding = Padding.Empty
                };
                // The active marker: a thin accent bar at the left edge of the inset cell. The cell
                // keeps its 12 px inset, so the bar never touches the sidebar edge.
                var bar = new Panel
                {
                    Dock = DockStyle.Left,
                    Width = LogicalToDeviceUnits(Theme.NavAccentBar),
                    BackColor = Theme.Primary,
                    Visible = false
                };

                cell.Controls.Add(button);
                cell.Controls.Add(bar);
                if (!visible && item.Reason is not null)
                    _tip.SetToolTip(cell, item.Reason);

                _groups.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.NavItemHeight)));
                _groups.RowCount++;
                _groups.Controls.Add(cell, 0, row++);
                _buttons.Add(new NavButton(item, button, bar));

                button.Click += (_, _) => SelectKey(item.Key);
            }
        }

        // Spacer absorbs any leftover height so no nav item can grow.
        _groups.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _groups.RowCount++;
        _groups.Controls.Add(new Panel { BackColor = Theme.Navy, Dock = DockStyle.Fill, Margin = Padding.Empty }, 0, row);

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
            if (entry.Item.State != ModuleVisibility.Visible) continue;

            entry.Button.BackColor = active ? Theme.SidebarActive : Theme.Navy;
            entry.Button.ForeColor = active ? Theme.OnDark : Theme.SidebarText;
            entry.Bar.Visible = active;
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

    private sealed record NavButton(NavItem Item, StyledButton Button, Panel Bar);
}
