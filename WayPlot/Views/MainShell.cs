using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

/// <summary>The main window. All layout is built with TableLayoutPanel/Dock in code.</summary>
public partial class MainShell : Form
{
    private readonly MainShellPresenter _presenter;
    private readonly IReadOnlyDictionary<string, Func<Control>> _views;

    private readonly TableLayoutPanel _root = new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = 2,
        RowCount = 4,
        BackColor = Theme.Background,
        Margin = Padding.Empty,
        Padding = Padding.Empty
    };
    private readonly NavSidebar _sidebar = new();
    private readonly TableLayoutPanel _topBar = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Theme.Surface,
        Margin = Padding.Empty,
        Padding = Padding.Empty
    };
    private readonly Label _screenTitle = new()
    {
        AutoSize = true,
        Dock = DockStyle.Fill,
        Font = Theme.Title,
        ForeColor = Theme.TextPrimary,
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly OrderedSlotPanel _topBarRight = new(FlowDirection.RightToLeft);
    private readonly Label _readOnly = new()
    {
        Dock = DockStyle.Fill,
        Font = Theme.BodyBold,
        ForeColor = Theme.TextPrimary,
        BackColor = Theme.WarningTint,
        Text = "Read-only workspace: subscription not active.",
        TextAlign = ContentAlignment.MiddleLeft,
        UseMnemonic = false,
        Margin = Padding.Empty
    };
    private readonly StateOverlay _overlay = new() { Dock = DockStyle.Fill };
    private readonly Panel _content = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Theme.Background,
        Margin = Padding.Empty
    };
    private readonly TableLayoutPanel _statusBar = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Theme.Surface,
        Margin = Padding.Empty,
        Padding = Padding.Empty
    };
    private readonly OrderedSlotPanel _statusLeft = new();
    private readonly OrderedSlotPanel _statusRight = new(FlowDirection.RightToLeft);

    private Guid? _pendingParcelId;
    private Guid? _pendingContactId;

    public MainShell(MainShellPresenter presenter, IReadOnlyDictionary<string, Func<Control>>? views = null)
    {
        _presenter = presenter;
        _views = views ?? new Dictionary<string, Func<Control>>();

        InitializeComponent();
        BuildLayout();

        Text = "WayPlot CRM";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(Theme.MinWindowWidth, Theme.MinWindowHeight);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Theme.Background;
        Font = Theme.Body;

        _sidebar.Subtitle = _presenter.Workspace;
        _sidebar.SelectedKeyChanged += (_, _) => ShowView(_sidebar.SelectedKey);

        var items = _presenter.BuildShellItems();
        _sidebar.SetItems(items, items.FirstOrDefault(item => item.State == ModuleVisibility.Visible)?.Key);

        AddTopBarItem(new Label
        {
            AutoSize = true,
            Font = Theme.BodyBold,
            ForeColor = Theme.TextPrimary,
            Text = _presenter.DisplayName,
            Margin = new Padding(Theme.SpaceSm, 0, Theme.SpaceMd, 0)
        }, 10);
        AddTopBarItem(new StatusPill
        {
            Text = _presenter.RoleName,
            Tone = PillTone.Neutral
        }, 20);

        var signOut = new LinkLabel
        {
            AutoSize = true,
            Font = Theme.Body,
            ForeColor = Theme.Primary,
            LinkColor = Theme.Primary,
            Text = "Sign out",
            Margin = new Padding(Theme.SpaceMd, 0, 0, 0)
        };
        signOut.LinkClicked += (_, _) => SignOut();
        AddTopBarItem(signOut, 30);

        var version = typeof(MainShell).Assembly.GetName().Version?.ToString() ?? "unknown";
        AddStatusItem(ShellStatusSide.Right, new Label
        {
            AutoSize = true,
            Font = Theme.Small,
            ForeColor = Theme.TextMuted,
            Text = $"v{version}",
            Margin = new Padding(Theme.SpaceSm, 0, Theme.SpaceMd, 0)
        }, 10);

        _readOnly.Visible = _presenter.ReadOnly;
        _root.RowStyles[1].Height = _presenter.ReadOnly ? LogicalToDeviceUnits(Theme.ControlHeight) : 0;

        var allHidden = _presenter.AllHiddenMessage(items);
        if (allHidden is not null)
        {
            _screenTitle.Text = _presenter.AppName;
            _overlay.SetEmpty(allHidden);
        }
    }

    public event EventHandler? SignOutRequested;
    public bool IsSigningOut { get; private set; }

    /// <summary>Adds a control to the top-bar right slot, ordered by Order.</summary>
    public void AddTopBarItem(Control item, int order = 0) => _topBarRight.AddItem(item, order);

    /// <summary>Adds a control to one status-strip slot, ordered by Order.</summary>
    public void AddStatusItem(ShellStatusSide side, Control item, int order = 0)
    {
        (side == ShellStatusSide.Left ? _statusLeft : _statusRight).AddItem(item, order);
    }

    public void ShowParcelOnMap(Guid parcelId)
    {
        _pendingParcelId = parcelId;
        _sidebar.SelectKey("parcel-map");
    }

    public void ShowContact(Guid contactId)
    {
        _pendingContactId = contactId;
        _sidebar.SelectKey("contacts");
    }

    private void BuildLayout()
    {
        var pad = LogicalToDeviceUnits(Theme.SpaceMd);

        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.SidebarWidth)));
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.TopBarHeight)));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.StatusStripHeight)));

        _topBar.ColumnCount = 2;
        _topBar.RowCount = 1;
        _topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _screenTitle.Margin = new Padding(pad, 0, pad, 0);
        _topBarRight.Margin = new Padding(0, 0, pad, 0);
        _topBar.Controls.Add(_screenTitle, 0, 0);
        _topBar.Controls.Add(_topBarRight, 1, 0);
        _topBar.Controls.Add(new Panel
        {
            Dock = DockStyle.Bottom,
            Height = LogicalToDeviceUnits(1),
            BackColor = Theme.Border
        });

        _content.Padding = new Padding(pad);
        _overlay.ContentControl = _content;

        _statusBar.ColumnCount = 2;
        _statusBar.RowCount = 1;
        _statusBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _statusBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _statusBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _statusLeft.Margin = new Padding(pad, 0, 0, 0);
        _statusRight.Margin = new Padding(0, 0, pad, 0);
        _statusBar.Controls.Add(_statusLeft, 0, 0);
        _statusBar.Controls.Add(_statusRight, 1, 0);

        _root.SetColumnSpan(_topBar, 2);
        _root.SetColumnSpan(_readOnly, 2);
        _root.SetColumnSpan(_statusBar, 2);
        _root.Controls.Add(_topBar, 0, 0);
        _root.Controls.Add(_readOnly, 0, 1);
        _root.Controls.Add(_sidebar, 0, 2);
        _root.Controls.Add(_overlay, 1, 2);
        _root.Controls.Add(_statusBar, 0, 3);
        Controls.Add(_root);
    }

    private void SignOut()
    {
        if (MessageBox.Show(
                this,
                "Sign out of this account?",
                "Sign out",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        foreach (var view in _content.Controls.Cast<Control>().ToList())
        {
            _content.Controls.Remove(view);
            view.Dispose();
        }

        try
        {
            DocumentTempFiles.Cleanup();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(
                this,
                "Some temporary document files could not be cleared.",
                "WayPlot CRM",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        IsSigningOut = true;
        SignOutRequested?.Invoke(this, EventArgs.Empty);
        Close();
    }

    private void ShowView(string? key)
    {
        if (key is null) return;

        foreach (var old in _content.Controls.Cast<Control>().ToList())
        {
            _content.Controls.Remove(old);
            old.Dispose();
        }

        if (!_views.TryGetValue(key, out var create)) return;
        Control view = create();
        view.Dock = DockStyle.Fill;
        // Hand the view its hand-off values BEFORE it is added: OnLoad can run as soon as it is added.
        if (view is ContactsView contactsView)
        {
            contactsView.ShowParcelOnMap = ShowParcelOnMap;
            contactsView.ShowContactSelection = _pendingContactId;
            _pendingContactId = null;
        }
        if (view is PipelineSummaryView summaryView)
        {
            summaryView.ShowContactRequested = ShowContact;
        }
        if (key == "parcel-map" && _pendingParcelId is { } parcelId
            && view is ParcelMapView mapView)
        {
            mapView.PendingParcelId = parcelId;
            _pendingParcelId = null;
        }

        _screenTitle.Text = _presenter.TitleFor(key);
        _content.Controls.Add(view);
        _overlay.SetContent();
    }
}
