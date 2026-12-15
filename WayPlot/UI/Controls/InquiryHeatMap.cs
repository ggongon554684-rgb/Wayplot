using System.Drawing.Drawing2D;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Entities;
using WayPlot.UI.Maps;

namespace WayPlot.UI.Controls;

/// <summary>
/// Where buyers are inquiring, on a real map: OpenStreetMap tiles under bubbles sized and coloured
/// by how many inquiries each region collected in the period. The view opens fitted to every plotted
/// region, so an admin sees the whole city and the busiest district at a glance, and it zooms with the
/// wheel and pans by dragging so neighbouring districts can be told apart. Regions without
/// coordinates fall back to a ranked heat grid, and if the tile server cannot be reached the grid is
/// drawn instead of an empty card.
/// </summary>
public sealed class InquiryHeatMap : Control
{
    private const int TilePixels = 256;
    // Parcels in one subdivision sit close together, so the deepest tile level is needed to keep
    // their bubbles apart. OpenStreetMap serves up to level 19.
    private const int MaxZoom = 19;
    private const int MinimumZoom = 2;

    // The smallest box the fit adds around the pins, about 55 m. A bigger floor (the old 0.01
    // degrees, about 1.1 km) dropped a tight cluster to a city view where every bubble overlapped.
    private const double MinimumPaddingDegrees = 0.0005;

    private static readonly HttpClient TileClient = CreateTileClient();

    // Shared across instances: the same city is drawn on the map and the dashboard.
    private static readonly Dictionary<string, Bitmap> TileCache = new();
    private static readonly HashSet<string> TileRequests = new();

    private readonly Font _labelFont = new("Segoe UI", 8f);
    private readonly Font _smallFont = new("Segoe UI", 7.5f, FontStyle.Regular);
    private readonly Font _attributionFont = new("Segoe UI", 6.75f, FontStyle.Regular);
    private readonly HashSet<string> _unavailable = new();
    private readonly ToolTip _hint = new();
    private readonly StyledButton _zoomOutButton = new() { Kind = ButtonKind.Secondary };
    private readonly StyledButton _zoomInButton = new() { Kind = ButtonKind.Secondary };
    private readonly StyledButton _fitButton = new() { Kind = ButtonKind.Secondary };

    private IReadOnlyList<BiHeatPoint> _points = [];
    private MapTileOptions _tiles = MapTileOptions.Default;
    private int? _zoom;
    private PointF? _centre;
    private bool _dragging;
    private Point _dragFrom;

    public InquiryHeatMap()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        AccessibleName = "Inquiries by region";

        _zoomOutButton.Text = "−";
        _zoomOutButton.TabStop = false;
        _zoomOutButton.Click += (_, _) => ZoomOut();
        _zoomInButton.Text = "+";
        _zoomInButton.TabStop = false;
        _zoomInButton.Click += (_, _) => ZoomIn();
        _fitButton.Text = "Fit all";
        _fitButton.Visible = false;
        _fitButton.TabStop = false;
        _fitButton.Click += (_, _) => FitAll();
        Controls.Add(_zoomOutButton);
        Controls.Add(_zoomInButton);
        Controls.Add(_fitButton);
        _hint.SetToolTip(_zoomInButton, "Zoom in");
        _hint.SetToolTip(_zoomOutButton, "Zoom out");
        _hint.SetToolTip(_fitButton, "Show every region");
        _hint.SetToolTip(this, "Scroll to zoom, drag to pan, double-click to fit every region.");
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public MapTileOptions Tiles
    {
        get => _tiles;
        set
        {
            _tiles = value ?? MapTileOptions.Default;
            Invalidate();
        }
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<BiHeatPoint> Points
    {
        get => _points;
        set
        {
            _points = value ?? [];
            FitAll();
            AccessibleDescription = _points.Count == 0
                ? "No inquiries in this period."
                : string.Join("; ", _points.Take(10).Select(point => $"{point.Label}: {point.Inquiries}"));
        }
    }

    /// <summary>Zooms in one level around the middle of the current view.</summary>
    public void ZoomIn() => ZoomTo(CurrentZoom() + 1);

    /// <summary>Zooms out one level around the middle of the current view.</summary>
    public void ZoomOut() => ZoomTo(CurrentZoom() - 1);

    /// <summary>Returns to the view that shows every pinned parcel.</summary>
    public void FitAll()
    {
        _zoom = null;
        _centre = null;
        _fitButton.Visible = false;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        var height = LogicalToDeviceUnits(28);
        var square = LogicalToDeviceUnits(30);
        var fitWidth = LogicalToDeviceUnits(72);
        var gap = LogicalToDeviceUnits(6);
        var top = LogicalToDeviceUnits(8);
        var right = Math.Max(LogicalToDeviceUnits(8), Width - LogicalToDeviceUnits(10));

        _fitButton.Size = new Size(fitWidth, height);
        _fitButton.Location = new Point(right - fitWidth, top);
        right -= fitWidth + gap;
        _zoomInButton.Size = new Size(square, height);
        _zoomInButton.Location = new Point(right - square, top);
        right -= square + gap;
        _zoomOutButton.Size = new Size(square, height);
        _zoomOutButton.Location = new Point(right - square, top);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (PlacedPoints().Count == 0)
            return;
        ZoomTo(CurrentZoom() + (e.Delta > 0 ? 1 : -1));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || _zoom is null)
            return;
        _dragging = true;
        _dragFrom = e.Location;
        Cursor = Cursors.SizeAll;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging || _zoom is not { } zoom || _centre is not { } centre)
            return;

        var tileSize = (double)LogicalToDeviceUnits(TilePixels);
        var (x, y) = Project(centre.X, centre.Y, zoom, tileSize);
        var (latitude, longitude) = Unproject(
            x - (e.X - _dragFrom.X), y - (e.Y - _dragFrom.Y), zoom, tileSize);
        _centre = new PointF((float)latitude, (float)longitude);
        _dragFrom = e.Location;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
        Cursor = Cursors.Default;
    }

    protected override void OnDoubleClick(EventArgs e)
    {
        base.OnDoubleClick(e);
        FitAll();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        var placed = PlacedPoints();
        if (_points.Count == 0)
        {
            DrawCentred(g, "No inquiries in this period yet.");
            return;
        }

        if (placed.Count == 0)
        {
            DrawRanked(g, MapArea());
            return;
        }

        var area = MapArea();
        var legend = new Rectangle(area.Left + LogicalToDeviceUnits(6),
            area.Bottom - LogicalToDeviceUnits(28), area.Width - LogicalToDeviceUnits(12),
            LogicalToDeviceUnits(22));
        var projection = ResolveView(placed, area);
        // The grid is the underpainting: tiles arrive one at a time, and without it the gaps
        // between them flash white while the map loads.
        DrawGrid(g, area);
        if (projection is not null)
        {
            DrawTiles(g, area, projection);
            DrawBubbles(g, area, placed, projection, legend);
        }
        else
        {
            DrawLegend(g, legend);
            DrawAttribution(g, area);
            return;
        }

        DrawLegend(g, legend);
        DrawAttribution(g, area);
    }

    private Rectangle MapArea() => new(
        LogicalToDeviceUnits(1), LogicalToDeviceUnits(1),
        Math.Max(1, Width - LogicalToDeviceUnits(2)),
        Math.Max(1, Height - LogicalToDeviceUnits(2)));

    private List<BiHeatPoint> PlacedPoints() =>
        _points.Where(point => point.Latitude is not null && point.Longitude is not null).ToList();

    private int CurrentZoom()
    {
        var placed = PlacedPoints();
        var view = placed.Count == 0 ? null : ResolveView(placed, MapArea());
        return view?.Zoom ?? 9;
    }

    private void ZoomTo(int zoom)
    {
        var placed = PlacedPoints();
        var area = MapArea();
        var view = placed.Count == 0 ? null : ResolveView(placed, area);
        if (view is null)
            return;

        // Keep whatever the reader is looking at under the middle of the card.
        var (latitude, longitude) = Unproject(
            view.OriginX + area.Width / 2.0, view.OriginY + area.Height / 2.0, view.Zoom, view.TileSize);
        _centre = new PointF((float)latitude, (float)longitude);
        _zoom = Math.Clamp(zoom, MinimumZoom, MaxZoom);
        _fitButton.Visible = true;
        Invalidate();
    }

    // ---------------------------------------------------------------- basemap

    private static HttpClient CreateTileClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("WayPlotCRM/1.0 (desktop; parcel map)");
        return client;
    }

    /// <summary>Web Mercator pixel of a coordinate inside one zoom level's world.</summary>
    private static (double X, double Y) Project(double latitude, double longitude, int zoom, double tileSize)
    {
        var clampedLatitude = Math.Clamp(latitude, -85.05112878, 85.05112878);
        var world = Math.Pow(2, zoom) * tileSize;
        var x = (longitude + 180.0) / 360.0 * world;
        var radians = clampedLatitude * Math.PI / 180.0;
        var y = (1.0 - Math.Log(Math.Tan(radians) + 1.0 / Math.Cos(radians)) / Math.PI) / 2.0 * world;
        return (x, y);
    }

    private static (double Latitude, double Longitude) Unproject(double x, double y, int zoom, double tileSize)
    {
        var world = Math.Pow(2, zoom) * tileSize;
        var longitude = x / world * 360.0 - 180.0;
        var latitude = 180.0 / Math.PI * Math.Atan(Math.Sinh(Math.PI - 2.0 * Math.PI * y / world));
        return (latitude, longitude);
    }

    private sealed record Projection(int Zoom, double OriginX, double OriginY, double TileSize, Rectangle Area)
    {
        public PointF ToPoint(double latitude, double longitude)
        {
            var (x, y) = Project(latitude, longitude, Zoom, TileSize);
            return new PointF((float)(x - OriginX + Area.Left), (float)(y - OriginY + Area.Top));
        }
    }

    private Projection? ResolveView(IReadOnlyList<BiHeatPoint> placed, Rectangle area)
    {
        var tileSize = (double)LogicalToDeviceUnits(TilePixels);
        if (_zoom is { } zoom && _centre is { } centre)
        {
            var (x, y) = Project(centre.X, centre.Y, zoom, tileSize);
            return new Projection(zoom, x - area.Width / 2.0, y - area.Height / 2.0, tileSize, area);
        }

        return FitProjection(placed, area, tileSize);
    }

    /// <summary>
    /// Chooses the closest zoom at which every pinned parcel still fits with a margin, then centres
    /// that box. The whole city is visible instead of a cropped corner of it.
    /// </summary>
    private static Projection? FitProjection(IReadOnlyList<BiHeatPoint> placed, Rectangle area, double tileSize)
    {
        var minLat = placed.Min(point => point.Latitude!.Value);
        var maxLat = placed.Max(point => point.Latitude!.Value);
        var minLng = placed.Min(point => point.Longitude!.Value);
        var maxLng = placed.Max(point => point.Longitude!.Value);

        // A single parcel, or a tight cluster, still needs a box with some size to zoom into.
        var latPadding = Math.Max((maxLat - minLat) * 0.15, MinimumPaddingDegrees);
        var lngPadding = Math.Max((maxLng - minLng) * 0.15, MinimumPaddingDegrees);
        minLat = Math.Max(-85, minLat - latPadding);
        maxLat = Math.Min(85, maxLat + latPadding);
        minLng = Math.Max(-180, minLng - lngPadding);
        maxLng = Math.Min(180, maxLng + lngPadding);

        var target = new SizeF(area.Width * 0.92f, area.Height * 0.86f);

        for (var zoom = MaxZoom; zoom >= MinimumZoom; zoom--)
        {
            var (left, top) = Project(maxLat, minLng, zoom, tileSize);
            var (right, bottom) = Project(minLat, maxLng, zoom, tileSize);
            var width = right - left;
            var height = bottom - top;
            if (width > target.Width || height > target.Height)
                continue;

            var centreX = (left + right) / 2;
            var centreY = (top + bottom) / 2;
            return new Projection(zoom,
                centreX - area.Width / 2.0,
                centreY - area.Height / 2.0,
                tileSize,
                area);
        }

        return null;
    }

    private bool DrawTiles(Graphics g, Rectangle area, Projection projection)
    {
        var tileSize = projection.TileSize;
        var firstColumn = (int)Math.Floor(projection.OriginX / tileSize);
        var lastColumn = (int)Math.Floor((projection.OriginX + area.Width) / tileSize);
        var firstRow = (int)Math.Floor(projection.OriginY / tileSize);
        var lastRow = (int)Math.Floor((projection.OriginY + area.Height) / tileSize);
        var tiles = (int)Math.Pow(2, projection.Zoom);
        var drewAnything = false;

        g.InterpolationMode = InterpolationMode.HighQualityBilinear;
        for (var column = firstColumn; column <= lastColumn; column++)
        {
            for (var row = firstRow; row <= lastRow; row++)
            {
                if (column < 0 || row < 0 || column >= tiles || row >= tiles)
                    continue;

                var destination = new Rectangle(
                    area.Left + (int)Math.Round(column * tileSize - projection.OriginX),
                    area.Top + (int)Math.Round(row * tileSize - projection.OriginY),
                    (int)Math.Ceiling(tileSize),
                    (int)Math.Ceiling(tileSize));
                var url = TileUrl(projection.Zoom, column, row);

                Bitmap? bitmap;
                lock (TileCache)
                    TileCache.TryGetValue(url, out bitmap);

                if (bitmap is null)
                {
                    RequestTile(url);
                    continue;
                }

                g.DrawImage(bitmap, destination);
                drewAnything = true;
            }
        }

        return drewAnything;
    }

    private string TileUrl(int zoom, int column, int row)
    {
        var template = _tiles.TileUrlTemplate;
        var subdomain = "abc"[(Math.Abs(column + row)) % 3].ToString();
        return template
            .Replace("{s}", subdomain)
            .Replace("{z}", zoom.ToString())
            .Replace("{x}", column.ToString())
            .Replace("{y}", row.ToString());
    }

    private void RequestTile(string url)
    {
        if (_unavailable.Contains(url))
            return;
        lock (TileCache)
        {
            if (TileCache.ContainsKey(url) || !TileRequests.Add(url))
                return;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                var bytes = await TileClient.GetByteArrayAsync(url);
                using var stream = new MemoryStream(bytes);
                using var loaded = Image.FromStream(stream);
                var bitmap = new Bitmap(loaded);
                lock (TileCache)
                {
                    if (TileCache.Count > 400)
                    {
                        foreach (var cached in TileCache.Values)
                            cached.Dispose();
                        TileCache.Clear();
                    }
                    TileCache[url] = bitmap;
                }
                Redraw();
            }
            catch (Exception exception) when (exception is HttpRequestException
                or TaskCanceledException or ArgumentException or IOException or OutOfMemoryException)
            {
                _unavailable.Add(url);
                Redraw();
            }
            finally
            {
                lock (TileCache)
                    TileRequests.Remove(url);
            }
        });
    }

    private void Redraw()
    {
        if (IsDisposed || !IsHandleCreated)
            return;
        try
        {
            BeginInvoke(new Action(Invalidate));
        }
        catch (InvalidOperationException)
        {
            // The control went away between the check and the post; nothing to repaint.
        }
    }

    // ---------------------------------------------------------------- demand

    private void DrawBubbles(Graphics g, Rectangle bounds, IReadOnlyList<BiHeatPoint> placed,
        Projection projection, Rectangle legend)
    {
        var max = Math.Max(1, placed.Max(point => point.Inquiries));
        var minRadius = LogicalToDeviceUnits(7);
        var maxRadius = LogicalToDeviceUnits(24);

        var bubbles = new List<(BiHeatPoint Point, Point Centre, int Radius)>();
        foreach (var point in placed.OrderBy(item => item.Inquiries))
        {
            var projected = projection.ToPoint(point.Latitude!.Value, point.Longitude!.Value);
            var radius = minRadius + (int)((maxRadius - minRadius) * (point.Inquiries / (double)max));

            // A parcel outside a zoomed view is left out rather than pinned to the edge, where it
            // would claim a place it does not have.
            if (projected.X < bounds.Left - radius || projected.X > bounds.Right + radius
                || projected.Y < bounds.Top - radius || projected.Y > bounds.Bottom + radius)
                continue;

            var x = Math.Clamp((int)projected.X, bounds.Left + radius, bounds.Right - radius);
            var y = Math.Clamp((int)projected.Y, bounds.Top + radius, bounds.Bottom - radius);
            var colour = HeatColour(point.Inquiries / (double)max);
            var circle = new Rectangle(x - radius, y - radius, radius * 2, radius * 2);

            using var halo = new SolidBrush(Color.FromArgb(190, Theme.Surface));
            g.FillEllipse(halo, Rectangle.Inflate(circle, 2, 2));
            using var fill = new SolidBrush(Color.FromArgb(168, colour));
            g.FillEllipse(fill, circle);
            using var ring = new Pen(colour, Math.Max(1.5f, DeviceDpi / 96f * 1.5f));
            g.DrawEllipse(ring, circle);
            bubbles.Add((point, new Point(x, y), radius));
        }

        // Labels go to the busiest regions only, one per bubble, and a label that would overlap
        // another (or leave the card) is skipped rather than drawn on top of it.
        var labels = new List<Rectangle>();
        foreach (var (point, centre, radius) in bubbles
                     .OrderByDescending(item => item.Point.Inquiries).ThenBy(item => item.Point.Label).Take(6))
        {
            var text = $"{point.Label} ({point.Inquiries})";
            var size = TextRenderer.MeasureText(g, text, _labelFont, new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            var gap = LogicalToDeviceUnits(3);
            if (size.Width > bounds.Width - gap * 2 || size.Height > bounds.Height - gap * 2)
                continue;
            var left = centre.X + radius + gap;
            if (left + size.Width > bounds.Right)
                left = centre.X - radius - gap - size.Width;
            left = Math.Clamp(left, bounds.Left + gap, bounds.Right - size.Width - gap);
            var top = Math.Clamp(centre.Y - size.Height / 2,
                bounds.Top + gap, bounds.Bottom - size.Height - gap);

            var label = new Rectangle(left, top, size.Width, size.Height);
            if (labels.Any(placedLabel => placedLabel.IntersectsWith(label)))
                continue;
            // The legend plate is painted over the map, so a label under it would show only its tail.
            if (label.IntersectsWith(Rectangle.Inflate(legend, 2, 2)))
                continue;

            using var backing = new SolidBrush(Color.FromArgb(232, Theme.Surface));
            g.FillRectangle(backing, Rectangle.Inflate(label, gap / 2 + 1, gap / 2 + 1));
            TextRenderer.DrawText(g, text, _labelFont, label, Theme.TextPrimary, TextFormatFlags.NoPrefix);
            labels.Add(label);
        }
    }

    /// <summary>The quiet fallback while tiles load, or when the tile server is unreachable.</summary>
    private void DrawGrid(Graphics g, Rectangle bounds)
    {
        using var wash = new SolidBrush(Color.FromArgb(246, 248, 250));
        g.FillRectangle(wash, bounds);
        using var grid = new Pen(Theme.Border) { DashStyle = DashStyle.Dot };
        for (var step = 1; step < 4; step++)
        {
            var x = bounds.Left + bounds.Width * step / 4;
            var y = bounds.Top + bounds.Height * step / 4;
            g.DrawLine(grid, x, bounds.Top, x, bounds.Bottom);
            g.DrawLine(grid, bounds.Left, y, bounds.Right, y);
        }
    }

    private void DrawRanked(Graphics g, Rectangle bounds)
    {
        // No pins yet: the same demand as a heat grid, so the screen still answers "where" by parcel.
        DrawGrid(g, bounds);
        var captionHeight = LogicalToDeviceUnits(18);
        var grid = new Rectangle(bounds.Left, bounds.Top, bounds.Width,
            Math.Max(1, bounds.Height - captionHeight));
        var columns = Math.Max(2, Math.Min(4, grid.Width / LogicalToDeviceUnits(130)));
        var rows = Math.Max(1, grid.Height / LogicalToDeviceUnits(56));
        var max = Math.Max(1, _points.Max(point => point.Inquiries));
        var shown = _points.Take(columns * rows).ToList();
        var cellWidth = Math.Max(1, grid.Width / columns);
        var cellHeight = Math.Max(1, grid.Height / rows);
        var gap = LogicalToDeviceUnits(4);

        for (var index = 0; index < shown.Count; index++)
        {
            var point = shown[index];
            var cell = new Rectangle(
                grid.Left + index % columns * cellWidth,
                grid.Top + index / columns * cellHeight,
                cellWidth, cellHeight);
            cell.Inflate(-gap, -gap);

            var colour = HeatColour(point.Inquiries / (double)max);
            using var brush = new SolidBrush(Color.FromArgb(210, colour));
            using var path = Theme.RoundedPath(cell, LogicalToDeviceUnits(Theme.CardRadius));
            g.FillPath(brush, path);

            var foreground = colour.GetBrightness() > 0.62f ? Theme.TextPrimary : Color.White;
            var text = new Rectangle(cell.Left + LogicalToDeviceUnits(6), cell.Top + LogicalToDeviceUnits(4),
                Math.Max(1, cell.Width - LogicalToDeviceUnits(12)), cell.Height - LogicalToDeviceUnits(8));
            TextRenderer.DrawText(g, point.Label, _smallFont, text, foreground,
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.WordBreak);
            TextRenderer.DrawText(g, $"{point.Inquiries}", _labelFont,
                new Rectangle(cell.Left + LogicalToDeviceUnits(6),
                    cell.Bottom - LogicalToDeviceUnits(22),
                    Math.Max(1, cell.Width - LogicalToDeviceUnits(12)), LogicalToDeviceUnits(18)),
                foreground, TextFormatFlags.NoPrefix | TextFormatFlags.Right);
        }

        TextRenderer.DrawText(g,
            "No parcel has a boundary or pin yet, so demand is shown as a heat grid.",
            _smallFont, new Point(bounds.Left, grid.Bottom + LogicalToDeviceUnits(2)), Theme.TextMuted,
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }

    private void DrawLegend(Graphics g, Rectangle bounds)
    {
        var swatch = LogicalToDeviceUnits(10);
        var text = "Fewer inquiries";
        var more = "More";
        var labelWidth = TextRenderer.MeasureText(text, _smallFont).Width;
        var moreWidth = TextRenderer.MeasureText(more, _smallFont).Width;
        var width = labelWidth + 8 * swatch + moreWidth + LogicalToDeviceUnits(24);

        // A surface behind the key keeps it readable over streets and water.
        var plate = new Rectangle(bounds.Left, bounds.Top, Math.Min(width, bounds.Width), bounds.Height);
        using (var fill = new SolidBrush(Color.FromArgb(238, Theme.Surface)))
        using (var edge = new Pen(Theme.Border))
        using (var path = Theme.RoundedPath(plate, LogicalToDeviceUnits(Theme.CardRadius)))
        {
            g.FillPath(fill, path);
            g.DrawPath(edge, path);
        }

        TextRenderer.DrawText(g, text, _smallFont,
            new Point(plate.Left + LogicalToDeviceUnits(6), plate.Top + LogicalToDeviceUnits(4)), Theme.TextMuted,
            TextFormatFlags.NoPrefix);
        var start = plate.Left + LogicalToDeviceUnits(6) + labelWidth + LogicalToDeviceUnits(8);
        for (var index = 0; index < 8; index++)
        {
            using var brush = new SolidBrush(HeatColour(index / 7.0));
            g.FillRectangle(brush, start + index * swatch, plate.Top + LogicalToDeviceUnits(4), swatch, swatch);
        }
        TextRenderer.DrawText(g, more, _smallFont,
            new Point(start + 8 * swatch + LogicalToDeviceUnits(6), plate.Top + LogicalToDeviceUnits(4)),
            Theme.TextMuted, TextFormatFlags.NoPrefix);
    }

    private void DrawAttribution(Graphics g, Rectangle bounds)
    {
        if (string.IsNullOrWhiteSpace(_tiles.Attribution))
            return;
        var size = TextRenderer.MeasureText(g, _tiles.Attribution, _attributionFont);
        var width = Math.Min(size.Width, Math.Max(1, bounds.Width / 2));
        var plate = new Rectangle(
            bounds.Right - width - LogicalToDeviceUnits(8),
            bounds.Bottom - size.Height - LogicalToDeviceUnits(4),
            width, size.Height);
        using var fill = new SolidBrush(Color.FromArgb(220, Theme.Surface));
        g.FillRectangle(fill, Rectangle.Inflate(plate, 2, 1));
        TextRenderer.DrawText(g, _tiles.Attribution, _attributionFont, plate, Theme.TextMuted,
            TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.Right |
            TextFormatFlags.EndEllipsis);
    }

    private void DrawCentred(Graphics g, string message) =>
        TextRenderer.DrawText(g, message, _smallFont, ClientRectangle, Theme.TextMuted,
            TextFormatFlags.NoPrefix | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

    /// <summary>Cool (few) to hot (many), on the palette's own colours.</summary>
    private static Color HeatColour(double fraction)
    {
        var clamped = Math.Clamp(fraction, 0, 1);
        var from = Theme.Primary;
        var to = Theme.Danger;
        return Color.FromArgb(
            (int)(from.R + (to.R - from.R) * clamped),
            (int)(from.G + (to.G - from.G) * clamped),
            (int)(from.B + (to.B - from.B) * clamped));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _labelFont.Dispose();
            _smallFont.Dispose();
            _attributionFont.Dispose();
            _hint.Dispose();
            _zoomOutButton.Dispose();
            _zoomInButton.Dispose();
        }
        base.Dispose(disposing);
    }
}
