using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;

namespace WayPlot.UI.Controls;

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
/// A small rounded status label with a tinted fill, matching text colour and no outline.
/// It takes only a string and a tone; the calling screen decides what the text means.
/// Default height follows the design system and scales with DPI.
/// </summary>
public sealed class StatusPill : Control
{
    private const int PillHeight = 22;

    private string _text = string.Empty;
    private PillTone _tone = PillTone.Neutral;
    private PillStyle? _statusStyle;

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
            _statusStyle = null;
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
            _statusStyle = null;
            _tone = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Sets the pill from a stage's runtime name. A name with no mapping falls back to Neutral,
    /// which uses the neutral pill pair.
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
    /// Renders a status by resolving its tint/text pair from StatusStyleRegistry. Unknown values
    /// keep their text and use the neutral pair.
    /// </summary>
    public void SetStatus(string category, string value) => SetStatus(category, value, value);

    /// <summary>
    /// Same colour lookup, but lets the caller keep a longer display string such as
    /// "Stage: 3" while the pair still comes from the plain status value.
    /// </summary>
    public void SetStatus(string category, string value, string? displayText)
    {
        _statusStyle = StatusStyleRegistry.Resolve(category, value);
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
        // P1.6: pills are tinted rounded labels with no outline. Skip the base Button paint so
        // its flat border cannot show through the tinted fill.
        var style = Enabled
            ? _statusStyle ?? ToneStyle(_tone)
            : new PillStyle(Theme.DisabledBack, Theme.DisabledText);
        PaintPill(e.Graphics, ClientRectangle, _text, Font, style);
    }

    /// <summary>Draws a stage pill into an owner-drawn list cell using the same shared palette and
    /// rounded path as the StatusPill control. Unknown stage names use the neutral pair.
    /// The legacy backColor argument is kept for source compatibility; P1.6 pills always use
    /// the resolved pair's fill.</summary>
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
            StatusStyleRegistry.Resolve("PipelineStage", text ?? string.Empty));
    }

    /// <summary>
    /// Draws a registry-coloured status pill into an owner-drawn grid cell. This is the same
    /// palette and rounded path as the StatusPill control; it exists because a DataGridView cell
    /// cannot host a control. The value selects the tint, the display text can be longer.
    /// </summary>
    public static void DrawStatusPill(
        System.Drawing.Graphics graphics,
        Rectangle bounds,
        string category,
        string value,
        string? displayText,
        Font font) =>
        PaintPill(
            graphics,
            bounds,
            displayText ?? value ?? string.Empty,
            font,
            StatusStyleRegistry.Resolve(category, value ?? string.Empty));

    private static void PaintPill(
        System.Drawing.Graphics graphics,
        Rectangle bounds,
        string text,
        Font font,
        PillStyle style)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || graphics is null) return;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        // Contract (docs/UI_MASTER_PROMPT.md section 2): pill radius is FULL, so a badge is a
        // capsule at any height. Keep the antialiased path, never a Region.
        var radius = Math.Max(1, bounds.Height / 2);
        using var path = Theme.RoundedPath(
            new Rectangle(bounds.Left, bounds.Top, bounds.Width - 1, bounds.Height - 1),
            radius);
        using var brush = new SolidBrush(style.Back);
        graphics.FillPath(brush, path);

        TextRenderer.DrawText(graphics, text, font, bounds, style.Text,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis |
            TextFormatFlags.NoPrefix);
    }

    private void FitToText()
    {
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
        var size = TextRenderer.MeasureText(_text, Font, new Size(int.MaxValue, int.MaxValue), flags);
        var pad = LogicalToDeviceUnits(Theme.SpaceSm);
        var height = LogicalToDeviceUnits(PillHeight);
        // Force the exact 22 logical px height through the setter (AutoSize can otherwise grow it).
        Height = height;
        Width = Math.Max(size.Width + pad * 2, LogicalToDeviceUnits(32));
        Height = height;
    }

    private static PillStyle ToneStyle(PillTone tone) => tone switch
    {
        PillTone.Primary => new PillStyle(Theme.PillNavyBack, Theme.PillNavyText),
        PillTone.Success => new PillStyle(Theme.PillGreenBack, Theme.PillGreenText),
        PillTone.Warning => new PillStyle(Theme.PillAmberBack, Theme.PillAmberText),
        PillTone.Danger => new PillStyle(Theme.PillRedBack, Theme.PillRedText),
        PillTone.Info => new PillStyle(Theme.PillBlueBack, Theme.PillBlueText),
        PillTone.Viewing => new PillStyle(Theme.PillPurpleBack, Theme.PillPurpleText),
        _ => new PillStyle(Theme.PillNeutralBack, Theme.PillNeutralText)
    };

    private static string? Normalise(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
}
