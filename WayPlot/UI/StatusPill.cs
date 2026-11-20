using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;

namespace WayPlot.UI;

/// <summary>A message tone. Stage colours are mapped separately by name in Theme.StageColor.</summary>
public enum PillTone
{
    Neutral,
    Primary,
    Success,
    Warning,
    Danger,
    Info,
    Viewing
}

/// <summary>
/// A small rounded status label. It takes only a string and a tone; the calling screen decides
/// what the text means. Default height follows the design system and scales with DPI.
/// </summary>
public sealed class StatusPill : Control
{
    private const int PillHeight = 24;

    private string _text = string.Empty;
    private PillTone _tone = PillTone.Neutral;
    private Color? _statusColour;

    public StatusPill()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.SmallBold;
        Margin = new Padding(Theme.SpaceXs, 0, Theme.SpaceXs, 0);
        TabStop = false;
        FitToText();
    }

    [AllowNull]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public override string Text
    {
        get => _text;
        set
        {
            var next = value ?? string.Empty;
            if (_text == next) return;
            _statusColour = null;
            _text = next;
            FitToText();
            Invalidate();
        }
    }

    [DefaultValue(PillTone.Neutral)]
    public PillTone Tone
    {
        get => _tone;
        set
        {
            if (_tone == value) return;
            _statusColour = null;
            _tone = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Sets the pill from a stage's runtime name. A name with no mapping falls back to Neutral,
    /// which uses the muted text colour.
    /// </summary>
    public void SetStage(string? stageName)
    {
        Text = stageName ?? string.Empty;
        Tone = Normalise(stageName) switch
        {
            "contacted" => PillTone.Info,
            "viewing" => PillTone.Viewing,
            "negotiation" => PillTone.Warning,
            "closed" => PillTone.Success,
            "lost" => PillTone.Danger,
            _ => PillTone.Neutral
        };
    }

    /// <summary>
    /// Renders a status by resolving its colour from StatusStyleRegistry. Unknown values keep
    /// their text and use the muted fallback colour.
    /// </summary>
    public void SetStatus(string category, string value)
    {
        _statusColour = StatusStyleRegistry.Resolve(category, value);
        var next = value ?? string.Empty;
        if (_text != next)
        {
            _text = next;
            FitToText();
        }
        Invalidate();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        FitToText();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 0 || Height <= 0) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var colour = _statusColour ?? ToneColour(_tone);

        using var path = Theme.RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), Height / 2);
        using var brush = new SolidBrush(Mix(colour, Surface(), 0.9f));
        using var pen = new Pen(colour);
        g.FillPath(brush, path);
        g.DrawPath(pen, path);

        TextRenderer.DrawText(g, _text, Font, ClientRectangle, colour,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
    }

    private void FitToText()
    {
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        var size = TextRenderer.MeasureText(_text, Font, new Size(int.MaxValue, int.MaxValue), flags);
        var pad = LogicalToDeviceUnits(Theme.SpaceSm);
        Width = Math.Max(size.Width + pad * 2, LogicalToDeviceUnits(32));
        Height = LogicalToDeviceUnits(PillHeight);
    }

    private static Color ToneColour(PillTone tone) => tone switch
    {
        PillTone.Primary => Theme.Primary,
        PillTone.Success => Theme.Success,
        PillTone.Warning => Theme.Warning,
        PillTone.Danger => Theme.Danger,
        PillTone.Info => Theme.Info,
        PillTone.Viewing => Theme.Viewing,
        _ => Theme.TextMuted
    };

    private Color Surface() => Parent?.BackColor == Color.Transparent ? Theme.Surface : Parent?.BackColor ?? Theme.Surface;

    private static Color Mix(Color colour, Color towards, float towardsWeight)
    {
        var w = Math.Clamp(towardsWeight, 0f, 1f);
        var inverse = 1f - w;
        return Color.FromArgb(
            (int)Math.Round(colour.R * inverse + towards.R * w),
            (int)Math.Round(colour.G * inverse + towards.G * w),
            (int)Math.Round(colour.B * inverse + towards.B * w));
    }

    private static string? Normalise(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
}
