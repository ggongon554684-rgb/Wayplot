using System.Drawing.Drawing2D;

namespace WayPlot.UI;

/// <summary>
/// One place for the desktop UI tokens. Screens must read colours, fonts and sizes from here
/// instead of declaring literals. Legacy member names are kept as aliases so existing screens
/// keep compiling while they are migrated screen by screen.
/// </summary>
public static class Theme
{
    // ---- Palette: M1 navy/white bento ----------------------------------------------
    public static readonly Color Primary = Hex("#1F3C88");
    public static readonly Color PrimaryDark = Hex("#162C66");
    public static readonly Color PrimaryTint = Hex("#E8EDFA");
    public static readonly Color Background = Hex("#F3F5FA");   // Canvas (window/page background)
    /// <summary>The page/canvas surface. An explicit name for Background.</summary>
    public static readonly Color Canvas = Background;
    public static readonly Color Surface = Hex("#FFFFFF");
    /// <summary>Foreground on dark/navy surfaces and primary buttons.</summary>
    public static readonly Color OnDark = Hex("#FFFFFF");
    public static readonly Color Border = Hex("#E4E9F3");
    public static readonly Color TextPrimary = Hex("#0F1B33");
    public static readonly Color TextMuted = Hex("#66738F");
    public static readonly Color DisabledBack = Hex("#EDF0F6");
    public static readonly Color DisabledText = Hex("#A3ADC2");
    public static readonly Color Success = Hex("#1E8E5A");
    public static readonly Color Warning = Hex("#B7791F");
    public static readonly Color Danger = Hex("#C0392B");
    public static readonly Color Info = Hex("#3F7DD8");

    /// <summary>The Viewing stage colour. It is a stage colour, not a semantic message tone.</summary>
    public static readonly Color Viewing = Hex("#7A5BC7");

    // ---- Sidebar (new M1 tokens) ---------------------------------------------------
    public static readonly Color Navy = Hex("#0B1D3F");         // sidebar background
    public static readonly Color SidebarActive = Hex("#1B3A78"); // active nav item
    public static readonly Color SidebarText = Hex("#D6DEEF");
    public static readonly Color SidebarTextMuted = Hex("#8EA0C4");

    // ---- Error / status text (migrated from the pre-existing #8F2A1B literal) ------
    public static readonly Color ErrorText = Hex("#8F2A1B");

    // Derived tints: the semantic colour blended towards white for pill/list backgrounds.
    public static readonly Color SuccessTint = Mix(Success, Surface, 0.88f);
    public static readonly Color WarningTint = Mix(Warning, Surface, 0.88f);
    public static readonly Color DangerTint = Mix(Danger, Surface, 0.88f);
    public static readonly Color InfoTint = Mix(Info, Surface, 0.88f);
    public static readonly Color ViewingTint = Mix(Viewing, Surface, 0.88f);

    // ---- Pill tint pairs (P1.6): tinted fill + matching text, never an outline ----
    public static readonly Color PillGreenBack = Hex("#E3F4EC");
    public static readonly Color PillGreenText = Hex("#17704A");
    public static readonly Color PillAmberBack = Hex("#FBF1DC");
    public static readonly Color PillAmberText = Hex("#8A5A0B");
    public static readonly Color PillRedBack = Hex("#FBE7E4");
    public static readonly Color PillRedText = Hex("#A93226");
    public static readonly Color PillBlueBack = Hex("#E6EEFB");
    public static readonly Color PillBlueText = Hex("#2A5CB0");
    public static readonly Color PillPurpleBack = Hex("#EEE9FA");
    public static readonly Color PillPurpleText = Hex("#5B3FA8");
    public static readonly Color PillNeutralBack = Hex("#EEF1F6");
    public static readonly Color PillNeutralText = Hex("#55607A");
    public static readonly Color PillNavyBack = PrimaryTint;
    public static readonly Color PillNavyText = Primary;

    // ---- Semantic tokens: new features use these names, never raw hex -------------
    // Surface, TextPrimary and TextMuted already existed in Phase 1 and are reused here.
    public static readonly Color SurfaceAlt = Hex("#F8FAFD");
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
    public const int GridRowHeight = 36;
    public const int NavItemHeight = 44;
    public const int SidebarWidth = 240;
    public const int TopBarHeight = 64;
    public const int StatusStripHeight = 28;
    public const int MinWindowWidth = 1100;
    public const int MinWindowHeight = 700;

    public const int ButtonHeight = ControlHeight;
    public const int CardRadius = 16;
    public const int ButtonRadius = 10;
    public const int InputRadius = 8;
    public const int TileRadius = 8;

    // ---- Typography --------------------------------------------------------------
    public static readonly Font Body = new("Segoe UI", 9.5f);
    public static readonly Font BodyBold = new("Segoe UI", 9.5f, FontStyle.Bold);
    public static readonly Font Small = new("Segoe UI", 8.5f);
    public static readonly Font SmallBold = new("Segoe UI", 8.5f, FontStyle.Bold);
    public static readonly Font Heading = SemiBold(12f);
    public static readonly Font Title = SemiBold(18f);
    public static readonly Font Nav = SemiBold(10f);
    public static readonly Font Stat = SemiBold(22f);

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
