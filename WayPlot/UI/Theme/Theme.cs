using System.Drawing.Drawing2D;
using WayPlot.UI.Controls;

namespace WayPlot.UI;

/// <summary>
/// One place for the desktop UI tokens. Screens must read colours, fonts and sizes from here
/// instead of declaring literals. Legacy member names are kept as aliases so existing screens
/// keep compiling while they are migrated screen by screen.
/// </summary>
public static class Theme
{
    // ---- Palette: navy chrome and actions + slate canvas with blue accents ----------
    public static readonly Color Primary = Hex("#2563EB");
    public static readonly Color PrimaryDark = Hex("#1D4ED8");
    public static readonly Color PrimaryTint = Hex("#EFF6FF");
    public static readonly Color Background = Hex("#F8FAFC");   // Canvas (window/page background)
    /// <summary>The page/canvas surface. An explicit name for Background.</summary>
    public static readonly Color Canvas = Background;
    public static readonly Color Surface = Hex("#FFFFFF");
    /// <summary>Foreground on dark/navy surfaces and primary buttons.</summary>
    public static readonly Color OnDark = Hex("#FFFFFF");
    public static readonly Color Border = Hex("#E2E8F0");
    public static readonly Color TextPrimary = Hex("#1E293B");
    public static readonly Color TextMuted = Hex("#64748B");
    public static readonly Color DisabledBack = Hex("#F1F5F9");
    public static readonly Color DisabledText = Hex("#94A3B8");
    public static readonly Color Success = Hex("#16A34A");
    public static readonly Color Warning = Hex("#D97706");
    public static readonly Color Danger = Hex("#DC2626");
    public static readonly Color Info = Hex("#2563EB");

    /// <summary>The Viewing stage colour. It is a stage colour, not a semantic message tone.</summary>
    public static readonly Color Viewing = Hex("#7C3AED");

    // ---- Sidebar (navy rail) -------------------------------------------------------
    public static readonly Color Navy = Hex("#172554");         // sidebar background
    public static readonly Color SidebarActive = Hex("#1E3A8A"); // active nav item
    public static readonly Color SidebarText = Hex("#CBD5E1");
    public static readonly Color SidebarTextMuted = Hex("#94A3B8");

    // ---- Error / status text (migrated from the pre-existing #8F2A1B literal) ------
    public static readonly Color ErrorText = Hex("#B91C1C");

    // Derived tints: the semantic colour blended towards white for pill/list backgrounds.
    public static readonly Color SuccessTint = Mix(Success, Surface, 0.88f);
    public static readonly Color WarningTint = Mix(Warning, Surface, 0.88f);
    public static readonly Color DangerTint = Mix(Danger, Surface, 0.88f);
    public static readonly Color InfoTint = Mix(Info, Surface, 0.88f);
    public static readonly Color ViewingTint = Mix(Viewing, Surface, 0.88f);

    // ---- Pill tint pairs (P1.6): tinted fill + matching text, never an outline ----
    public static readonly Color PillGreenBack = Hex("#DCFCE7");
    public static readonly Color PillGreenText = Hex("#15803D");
    public static readonly Color PillAmberBack = Hex("#FEF3C7");
    public static readonly Color PillAmberText = Hex("#B45309");
    public static readonly Color PillRedBack = Hex("#FEE2E2");
    public static readonly Color PillRedText = Hex("#B91C1C");
    public static readonly Color PillBlueBack = Hex("#DBEAFE");
    public static readonly Color PillBlueText = Hex("#1D4ED8");
    public static readonly Color PillPurpleBack = Hex("#EDE9FE");
    public static readonly Color PillPurpleText = Hex("#6D28D9");
    public static readonly Color PillNeutralBack = Hex("#F1F5F9");
    public static readonly Color PillNeutralText = Hex("#475569");
    public static readonly Color PillNavyBack = PrimaryTint;
    public static readonly Color PillNavyText = Primary;

    // ---- Semantic tokens: new features use these names, never raw hex -------------
    // Surface, TextPrimary and TextMuted already existed in Phase 1 and are reused here.
    public static readonly Color SurfaceAlt = Hex("#F8FAFC");
    public static readonly Color Accent = Primary;
    public static readonly Color Positive = Success;
    public static readonly Color Negative = Danger;
    public static readonly Color Caution = Warning;
    public static readonly Color InfoColor = Info;

    // ---- Legacy aliases (do not remove until all screens use the semantic names) --
    public static readonly Color Page = Background;
    public static readonly Color Text = TextPrimary;
    public static readonly Color Muted = TextMuted;
    public static readonly Color SurfaceHover = PrimaryTint;
    public static readonly Color Disabled = DisabledText;

    // ---- Spacing and sizes -------------------------------------------------------
    public const int SpaceXs = 4;
    public const int SpaceSm = 8;
    public const int SpaceMd = 12;
    public const int SpaceLg = 16;
    public const int SpaceXl = 24;

    public const int ControlHeight = 32;
    /// <summary>Horizontal padding of a button in a crowded action row (denser than a form button).</summary>
    public const int ToolbarButtonPad = SpaceSm;
    public const int GridRowHeight = 38;
    public const int NavItemHeight = 40;
    /// <summary>Width of the accent bar marking the active nav item.</summary>
    public const int NavAccentBar = 3;
    public const int SidebarWidth = 240;
    public const int TopBarHeight = 64;
    public const int StatusStripHeight = 28;
    public const int MinWindowWidth = 1100;
    public const int MinWindowHeight = 700;

    public const int ButtonHeight = ControlHeight;
    public const int CardRadius = 8;
    public const int ButtonRadius = 6;
    public const int InputRadius = 6;
    public const int TileRadius = 8;

    // ---- Typography --------------------------------------------------------------
    public static readonly Font Body = new("Segoe UI", 10f);
    public static readonly Font BodyBold = new("Segoe UI", 10f, FontStyle.Bold);
    public static readonly Font Small = new("Segoe UI", 9f);
    public static readonly Font SmallBold = new("Segoe UI", 9f, FontStyle.Bold);
    public static readonly Font Heading = SemiBold(13f);
    public static readonly Font Title = SemiBold(20f);
    public static readonly Font Nav = SemiBold(10f);
    public static readonly Font Stat = SemiBold(24f);

    // ---- Stage colours -----------------------------------------------------------
    /// <summary>
    /// Maps a stage's runtime name to its colour. Names come from IPipelineStageProvider;
    /// an unrecognised name deliberately falls back to TextMuted.
    /// </summary>
    public static Color StageColor(string? stageName) => Normalise(stageName) switch
    {
        "new" => TextMuted,
        "contacted" => Info,
        "viewing" => Viewing,
        "negotiation" => Warning,
        "closed" => Success,
        "lost" => Danger,
        _ => TextMuted
    };

    // ---- Shared helpers ----------------------------------------------------------
    public static (Color Fore, Color Back) ChipColors(ChipKind kind) => kind switch
    {
        ChipKind.Green => (Success, SuccessTint),
        ChipKind.Amber => (Warning, WarningTint),
        ChipKind.Red => (Danger, DangerTint),
        _ => (Viewing, ViewingTint)
    };

    /// <summary>A rounded rectangle. Pass Width - 1 / Height - 1 when drawing a border.</summary>
    public static GraphicsPath RoundedPath(Rectangle r, int radius)
    {
        var d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>Creates a themed button. StyledButton owns the single styling implementation.</summary>
    public static Button CreateButton(string text, bool primary = true) =>
        new StyledButton { Text = text, Primary = primary };

    /// <summary>Creates a themed button with its full kind, so Danger/Link never lose their style.</summary>
    public static Button CreateButton(string text, ButtonKind kind) =>
        new StyledButton { Text = text, Kind = kind };

    /// <summary>
    /// Applies the grid palette only. It never changes selection mode, edit flags, sorting or
    /// any other behaviour: callers keep control of those.
    /// </summary>
    public static void StyleGrid(DataGridView grid)
    {
        ArgumentNullException.ThrowIfNull(grid);

        grid.BackgroundColor = Surface;
        grid.GridColor = Border;
        grid.BorderStyle = BorderStyle.None;
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.Font = Body;
        grid.ForeColor = TextPrimary;
        grid.EnableHeadersVisualStyles = false;
        grid.RowTemplate.Height = grid.LogicalToDeviceUnits(GridRowHeight);

        var cellPadding = new Padding(SpaceSm, 0, SpaceSm, 0);
        var cells = grid.DefaultCellStyle;
        cells.Font = Body;
        cells.BackColor = Surface;
        cells.ForeColor = TextPrimary;
        cells.SelectionBackColor = PrimaryTint;
        cells.SelectionForeColor = TextPrimary;
        cells.Padding = cellPadding;

        var alternating = grid.AlternatingRowsDefaultCellStyle;
        alternating.Font = Body;
        alternating.BackColor = Surface;
        alternating.ForeColor = TextPrimary;
        alternating.SelectionBackColor = PrimaryTint;
        alternating.SelectionForeColor = TextPrimary;
        alternating.Padding = cellPadding;

        var headers = grid.ColumnHeadersDefaultCellStyle;
        headers.Font = SmallBold;
        headers.BackColor = SurfaceAlt;
        headers.ForeColor = TextMuted;
        headers.SelectionBackColor = SurfaceAlt;
        headers.SelectionForeColor = TextMuted;
        headers.Padding = cellPadding;

        grid.RowHeadersDefaultCellStyle.Font = Small;
        grid.RowHeadersDefaultCellStyle.BackColor = SurfaceAlt;
        grid.RowHeadersDefaultCellStyle.ForeColor = TextMuted;
    }

    private static string? Normalise(string? stageName) =>
        string.IsNullOrWhiteSpace(stageName) ? null : stageName.Trim().ToLowerInvariant();

    private static Font SemiBold(float size)
    {
        try
        {
            if (FontFamily.Families.Any(f => f.Name.Equals("Segoe UI Semibold", StringComparison.OrdinalIgnoreCase)))
                return new Font("Segoe UI Semibold", size);
        }
        catch (Exception)
        {
            // Fall through to the regular family with a bold weight.
        }
        return new Font("Segoe UI", size, FontStyle.Bold);
    }

    private static Color Mix(Color colour, Color towards, float towardsWeight)
    {
        var w = Math.Clamp(towardsWeight, 0f, 1f);
        var inverse = 1f - w;
        return Color.FromArgb(
            (int)Math.Round(colour.R * inverse + towards.R * w),
            (int)Math.Round(colour.G * inverse + towards.G * w),
            (int)Math.Round(colour.B * inverse + towards.B * w));
    }

    private static Color Hex(string html) => ColorTranslator.FromHtml(html);
}
