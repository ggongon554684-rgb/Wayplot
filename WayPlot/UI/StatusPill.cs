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
    private const int PillHeight = 22;

    private string _text = string.Empty;
    private PillTone _tone = PillTone.Neutral;
    private Color? _statusColour;

    public StatusPill()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.Small;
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
    public void SetStatus(string category, string value) => SetStatus(category, value, value);

    /// <summary>
    /// Same colour lookup, but lets the caller keep a longer display string such as
    /// "Stage: 3" while the colour still comes from the plain status value.
    /// </summary>
    public void SetStatus(string category, string value, string? displayText)
    {
        _statusColour = StatusStyleRegistry.Resolve(category, value);
        var next = displayText ?? value ?? string.Empty;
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
        PaintPill(
            e.Graphics,
            ClientRectangle,
            _text,
            Font,
            Enabled ? _statusColour ?? ToneColour(_tone) : Theme.DisabledText,
            Enabled,
            Surface());
    }

    /// <summary>Draws a stage pill into an owner-drawn list cell using the same shared palette and
    /// rounded path as the StatusPill control. Unknown stage names use the muted fallback.</summary>
    public static void DrawStagePill(
        System.Drawing.Graphics graphics,
        Rectangle bounds,
        string? text,
        Font font,
        Color backColor = default)
    {
        PaintPill(
            graphics,
            bounds,
            text ?? string.Empty,
            font,
            StatusStyleRegistry.Resolve("PipelineStage", text ?? string.Empty),
            enabled: true,
            backColor == Color.Empty ? Theme.Surface : backColor);
    }

    private static void PaintPill(
        System.Drawing.Graphics graphics,
        Rectangle bounds,
        string text,
        Font font,
        Color colour,
        bool enabled,
        Color backColor)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || graphics is null) return;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Theme.RoundedPath(
            new Rectangle(bounds.Left, bounds.Top, bounds.Width - 1, bounds.Height - 1),
            bounds.Height / 2);
        using var brush = new SolidBrush(Mix(colour, enabled ? backColor : Theme.DisabledBack, 0.9f));
        using var pen = new Pen(enabled ? colour : Theme.Border);
        graphics.FillPath(brush, path);
        graphics.DrawPath(pen, path);

        TextRenderer.DrawText(graphics, text, font, bounds, colour,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix);
    }

    private void FitToText()
    {
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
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
