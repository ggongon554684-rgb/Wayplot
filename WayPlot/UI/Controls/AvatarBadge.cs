using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace WayPlot.UI.Controls;

/// <summary>Diameter families for an avatar badge.</summary>
public enum AvatarSize
{
    Small,
    Medium,
    Large
}

/// <summary>
/// A circle showing a person's initials, filled with a stable colour derived from the name.
/// It references no domain type: the colour comes from five navy-family tints.
/// </summary>
public sealed class AvatarBadge : Control
{
    // Five navy-family tints the badge fill can take.
    private static readonly Color[] Tints =
    [
        Theme.Navy,
        Theme.SidebarActive,
        Theme.Primary,
        Theme.PrimaryDark,
        Theme.Info
    ];

    private string _personName = string.Empty;
    private AvatarSize _badgeSize = AvatarSize.Medium;
    private Color _fill = Tints[0];

    public AvatarBadge()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        TabStop = false;
        ApplySize();
    }

    /// <summary>The full name or label used for the initials and fill colour.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string PersonName
    {
        get => _personName;
        set
        {
            _personName = value ?? string.Empty;
            _fill = Tints[Math.Abs(StableHash(_personName)) % Tints.Length];
            Invalidate();
        }
    }

    /// <summary>The diameter family. Sets the control size and font together.</summary>
    [DefaultValue(AvatarSize.Medium)]
    public AvatarSize BadgeSize
    {
        get => _badgeSize;
        set
        {
            if (_badgeSize == value) return;
            _badgeSize = value;
            ApplySize();
        }
    }

    private void ApplySize()
    {
        var diameter = _badgeSize switch
        {
            AvatarSize.Small => LogicalToDeviceUnits(28),
            AvatarSize.Large => LogicalToDeviceUnits(48),
            _ => LogicalToDeviceUnits(36)
        };
        Size = new Size(diameter, diameter);
        Font = _badgeSize switch
        {
            AvatarSize.Small => Theme.SmallBold,
            AvatarSize.Large => Theme.Heading,
            _ => Theme.Nav
        };
        Invalidate();
    }

    /// <summary>
    /// Returns the first letter of each of the first two whitespace-separated words that start
    /// with a letter. Leading and trailing punctuation is ignored, so "Admin (Tenant A)" is "AT".
    /// A name with no letter-initial word returns "?".
    /// </summary>
    public static string Initials(string name)
    {
        Span<char> initials = stackalloc char[2];
        var count = 0;
        foreach (var word in (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var first = 0;
            while (first < word.Length && !char.IsLetter(word[first])) first++;
            if (first == word.Length) continue;
            initials[count++] = char.ToUpperInvariant(word[first]);
            if (count == initials.Length) break;
        }
        return count == 0 ? "?" : new string(initials[..count]);
    }

    private static int StableHash(string value)
    {
        unchecked
        {
            var hash = 17;
            foreach (var ch in value)
                hash = hash * 31 + ch;
            return hash;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 0 || Height <= 0) return;

        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using var brush = new SolidBrush(_fill);
        g.FillEllipse(brush, 0, 0, Width - 1, Height - 1);

        var initials = Initials(_personName);
        TextRenderer.DrawText(g, initials, Font, ClientRectangle, Theme.OnDark,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
            TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }
}
