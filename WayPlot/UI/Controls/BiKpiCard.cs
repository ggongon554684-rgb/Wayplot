using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace WayPlot.UI.Controls;

/// <summary>
/// One clickable KPI card for the business intelligence dashboard. The caption and note are left
/// aligned because they are text; the value is right aligned because it is a number. Clicking the
/// card opens the table and description behind the number.
/// </summary>
public sealed class BiKpiCard : Control
{
    private string _caption = string.Empty;
    private string _value = string.Empty;
    private string _note = string.Empty;
    private bool _hover;
    private Font? _fittedValueFont;
    private string _fittedValueKey = string.Empty;

    public BiKpiCard()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
        BackColor = Color.Transparent;
        Height = 104;
        TabStop = true;
        Cursor = Cursors.Hand;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Caption
    {
        get => _caption;
        set { _caption = value ?? string.Empty; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Value
    {
        get => _value;
        set { _value = value ?? string.Empty; Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Note
    {
        get => _note;
        set { _note = value ?? string.Empty; Invalidate(); }
    }

    public event EventHandler? Activated;

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var path = Theme.RoundedPath(bounds, Theme.CardRadius))
        using (var fill = new SolidBrush(Theme.Surface))
        using (var pen = new Pen(_hover || Focused ? Theme.Primary : Theme.Border))
        {
            g.FillPath(fill, path);
            g.DrawPath(pen, path);
        }

        const TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                                     TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        const TextFormatFlags right = TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                                      TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;

        var pad = LogicalToDeviceUnits(Theme.SpaceLg);
        var captionRect = new Rectangle(pad, pad, Width - pad * 2, LogicalToDeviceUnits(20));
        TextRenderer.DrawText(g, _caption, Theme.Small, captionRect, Theme.TextMuted, left);

        // Numbers are right aligned so a column of cards reads as one value column. A long amount
        // shrinks to fit instead of ending in an ellipsis the reader cannot resolve.
        var valueRect = new Rectangle(pad, LogicalToDeviceUnits(32), Width - pad * 2, LogicalToDeviceUnits(36));
        TextRenderer.DrawText(g, _value, ValueFontFor(valueRect.Width), valueRect, Theme.Navy, right);

        var noteRect = new Rectangle(pad, Height - pad - LogicalToDeviceUnits(18), Width - pad * 2 - LogicalToDeviceUnits(18),
            LogicalToDeviceUnits(18));
        TextRenderer.DrawText(g, _note, Theme.Small, noteRect, Theme.TextMuted, left);

        var chevron = new Rectangle(Width - pad - LogicalToDeviceUnits(14), Height - pad - LogicalToDeviceUnits(20),
            LogicalToDeviceUnits(14), LogicalToDeviceUnits(18));
        TextRenderer.DrawText(g, "›", Theme.BodyBold, chevron, Theme.Primary, right);
    }

    private const float MinimumValueSize = 11f;

    private int MeasureValue(Font font) =>
        TextRenderer.MeasureText(_value, font, new Size(int.MaxValue, int.MaxValue),
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;

    /// <summary>Theme.Stat at full size, stepped down until the whole amount fits the card.</summary>
    private Font ValueFontFor(int available)
    {
        var key = _value + "|" + available;
        if (_fittedValueFont is not null && _fittedValueKey == key)
            return _fittedValueFont;

        if (_fittedValueFont is not null && !ReferenceEquals(_fittedValueFont, Theme.Stat))
            _fittedValueFont.Dispose();
        _fittedValueFont = null;
        _fittedValueKey = key;

        var font = Theme.Stat;
        if (available > 0 && _value.Length > 0)
        {
            var width = MeasureValue(font);
            if (width > available)
            {
                // The estimate gets close; the loop guarantees the drawn text fits, because a GDI
                // measurement and the drawn run can differ by a few pixels on the peso sign.
                var size = Math.Max(MinimumValueSize, font.Size * available / width * 0.95f);
                var fitted = new Font(font.FontFamily, size, font.Style, GraphicsUnit.Point);
                while (size > MinimumValueSize && MeasureValue(fitted) > available)
                {
                    size -= 0.5f;
                    fitted.Dispose();
                    fitted = new Font(font.FontFamily, size, font.Style, GraphicsUnit.Point);
                }
                font = fitted;
            }
        }

        _fittedValueFont = font;
        return font;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _fittedValueFont is not null && !ReferenceEquals(_fittedValueFont, Theme.Stat))
            _fittedValueFont.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left) Activated?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is not (Keys.Enter or Keys.Space)) return;
        Activated?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }
}
