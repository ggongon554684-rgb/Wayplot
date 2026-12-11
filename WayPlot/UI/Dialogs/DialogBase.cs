using System.ComponentModel;
using System.Drawing;
using WayPlot.UI.Controls;

namespace WayPlot.UI.Dialogs;

/// <summary>
/// Shared chrome for modal dialogs: a heading, a content host and a right-aligned footer.
/// Concrete dialogs decide their own fields and actions; no domain type is referenced here.
/// </summary>
public abstract class DialogBase : Form
{
    private readonly Label _heading = new()
    {
        Dock = DockStyle.Fill,
        Font = Theme.Heading,
        ForeColor = Theme.TextPrimary,
        TextAlign = ContentAlignment.MiddleLeft
    };

    protected DialogBase()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false;
        MinimizeBox = false;
        MaximizeBox = false;
        BackColor = Theme.Background;
        ForeColor = Theme.TextPrimary;
        Font = Theme.Body;
        MinimumSize = new Size(LogicalToDeviceUnits(520), LogicalToDeviceUnits(320));

        var padding = LogicalToDeviceUnits(Theme.SpaceLg);
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Background,
            Padding = new Padding(padding),
            Margin = Padding.Empty
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.TopBarHeight - Theme.SpaceMd)));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(48)));

        ContentPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            Padding = new Padding(padding),
            Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0),
            AutoScroll = true
        };
        FooterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            BackColor = Theme.Background,
            WrapContents = false,
            Padding = Padding.Empty,
            Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0)
        };

        root.Controls.Add(_heading, 0, 0);
        root.Controls.Add(ContentPanel, 0, 1);
        root.Controls.Add(FooterPanel, 0, 2);
        Controls.Add(root);
    }

    /// <summary>The title shown in the dialog chrome.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Heading
    {
        get => _heading.Text;
        set => _heading.Text = value ?? string.Empty;
    }

    /// <summary>Host for dialog fields. Docked Fill.</summary>
    protected Panel ContentPanel { get; }

    /// <summary>Right-aligned footer host. Buttons are added through AddFooterButton.</summary>
    protected FlowLayoutPanel FooterPanel { get; }

    /// <summary>Adds a themed footer button. The caller still owns its click handler.</summary>
    protected StyledButton AddFooterButton(string text, bool primary, DialogResult result)
    {
        var button = new StyledButton { Text = text, Primary = primary, DialogResult = result };
        FooterPanel.Controls.Add(button);
        return button;
    }

    private TableLayoutPanel? _contentStack;

    /// <summary>Adds a content section to a vertical stack inside the scrolling content host.</summary>
    protected void AddSection(FormSection section)
    {
        ArgumentNullException.ThrowIfNull(section);
        if (_contentStack is null)
        {
            // Dock=Top, not Fill: a filling child is always exactly as tall as the host, so the
            // host's AutoScroll never sees content taller than itself and long dialogs clip.
            _contentStack = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 1,
                RowCount = 0,
                AutoSize = true,
                BackColor = Theme.Surface,
                Margin = Padding.Empty
            };
            _contentStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            ContentPanel.Controls.Add(_contentStack);
        }
        section.Dock = DockStyle.Fill;
        _contentStack.RowCount++;
        _contentStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _contentStack.Controls.Add(section, 0, _contentStack.RowCount - 1);
    }

    /// <summary>
    /// Sizes the form to its content, capped at 90% of the working area so a long dialog scrolls
    /// instead of overflowing the screen. Uses only current-screen bounds; no DPI reporting (S16).
    /// </summary>
    protected void FitToContent()
    {
        ContentPanel.PerformLayout();
        var padding = LogicalToDeviceUnits(Theme.SpaceLg);
        var preferred = ContentPanel.GetPreferredSize(new Size(ContentPanel.ClientSize.Width, 0));
        Rectangle working;
        try
        {
            working = Screen.FromHandle(Handle).WorkingArea;
        }
        catch (Exception)
        {
            working = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1024, 768);
        }
        var maxWidth = Math.Max(LogicalToDeviceUnits(520), (int)(working.Width * 0.9));
        var maxHeight = Math.Max(LogicalToDeviceUnits(320), (int)(working.Height * 0.9));
        var width = Math.Clamp(preferred.Width + padding * 2, LogicalToDeviceUnits(520), maxWidth);
        var height = Math.Clamp(
            preferred.Height + FooterPanel.Height + padding * 4,
            LogicalToDeviceUnits(320),
            maxHeight);
        ClientSize = new Size(width, height);

        // The preferred size above does not account for the content host's own padding, so a
        // dialog can come out a few pixels short and clip its last row. Grow to fit, up to the cap.
        if (_contentStack is not null)
        {
            var shortfall = _contentStack.Height + ContentPanel.Padding.Vertical - ContentPanel.ClientSize.Height;
            if (shortfall > 0)
                ClientSize = new Size(ClientSize.Width, Math.Min(ClientSize.Height + shortfall, maxHeight));
        }
    }
}
