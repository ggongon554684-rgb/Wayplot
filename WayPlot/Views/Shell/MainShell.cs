using WayPlot.domain.Services.Staff.Actions;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.Presenters.Shell;
using WayPlot.UI.Access;
using WayPlot.UI.Controls;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Layout;
using WayPlot.Views.Shared.Actions;
using WayPlot.Views.Shared.BusinessIntelligence;
using WayPlot.Views.Shared.Campaigns;
using WayPlot.Views.Shared.DataCollection;
using WayPlot.Views.Shared.DealsPayments;
using WayPlot.Views.Shared.MainTransaction;

namespace WayPlot.Views.Shell;

/// <summary>The main window. All layout is built with TableLayoutPanel/Dock in code.</summary>
public partial class MainShell : Form
{
    private readonly MainShellPresenter _presenter;
    private readonly IReadOnlyDictionary<string, Func<Control>> _views;
    private static readonly TimeSpan ReminderRefreshInterval = TimeSpan.FromSeconds(30);

    private readonly IActionInboxService? _reminders;
    private readonly ToolTip _reminderTip = new();
    private ReminderBell? _reminderBell;
    private ReminderPopup? _reminderPopup;
    private ActionInbox? _reminderInbox;
    private ActionsView? _actionsView;
    private string? _pendingReminderSignature;
    private DateTime _reminderCountAtUtc = DateTime.MinValue;
    private DateTime _bellPopupClosedAtUtc = DateTime.MinValue;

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
    private readonly OrderedSlotPanel _topBarRight = new(FlowDirection.LeftToRight);
    private readonly Label _displayName = new()
    {
        AutoSize = true,
        Font = Theme.BodyBold,
        ForeColor = Theme.TextPrimary,
        UseMnemonic = false
    };
    private readonly ToolTip _displayNameToolTip = new();
    private int _displayNamePreferredWidth;
    private bool _sizingDisplayName;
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
    // AutoScroll is the shell's only escape hatch at the 700px minimum window height: a hosted screen
    // that cannot do its job in less than its designed height sets MinimumSize and this panel scrolls it
    // instead of squeezing fixed-height rows until the record list disappears. A Dock=Fill child without
    // a MinimumSize still fills exactly, so screens that scroll themselves (business intelligence) are
    // unaffected and never grow a second scrollbar.
    private readonly Panel _content = new()
    {
        Dock = DockStyle.Fill,
        BackColor = Theme.Background,
        Margin = Padding.Empty,
        AutoScroll = true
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
    private Guid? _pendingDealId;
    private Guid? _pendingLeadId;
    private BiCampaignSeed? _pendingCampaignSeed;
    private IReadOnlySet<string> _visibleKeys = new HashSet<string>();

    public MainShell(
        MainShellPresenter presenter,
        IReadOnlyDictionary<string, Func<Control>>? views = null,
        IActionInboxService? reminders = null)
    {
        _presenter = presenter;
        _views = views ?? new Dictionary<string, Func<Control>>();
        _reminders = reminders;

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
        _visibleKeys = items
            .Where(item => item.State == ModuleVisibility.Visible)
            .Select(item => item.Key)
            .ToHashSet(StringComparer.Ordinal);
        _sidebar.SetItems(items, items.FirstOrDefault(item => item.State == ModuleVisibility.Visible)?.Key);

        var barHeight = LogicalToDeviceUnits(Theme.ControlHeight);

        var avatar = new AvatarBadge
        {
            PersonName = _presenter.DisplayName,
            BadgeSize = AvatarSize.Small
        };
        avatar.Margin = new Padding(0, (barHeight - avatar.Height) / 2, LogicalToDeviceUnits(Theme.SpaceSm), 0);
        AddTopBarItem(avatar, 0);

        _displayName.Text = _presenter.DisplayName;
        _displayNamePreferredWidth = TextRenderer.MeasureText(_displayName.Text, _displayName.Font).Width
            + LogicalToDeviceUnits(Theme.SpaceSm);
        _displayNameToolTip.SetToolTip(_displayName, _displayName.Text);
        _displayName.Cursor = Cursors.Hand;
        _displayName.Click += (_, _) => AccountRequested?.Invoke();
        AddTopBarItem(_displayName, 10);

        // The reminder bell sits in the header for anyone who can see the Actions screen, so a
        // follow-up is visible without opening the inbox.
        if (_reminders is not null
            && items.Any(item => item.Key == "actions" && item.State == ModuleVisibility.Visible))
        {
            _reminderBell = new ReminderBell { Name = "reminderBell" };
            _reminderBell.Margin = new Padding(0,
                (barHeight - _reminderBell.Height) / 2, LogicalToDeviceUnits(Theme.SpaceMd), 0);
            _reminderBell.Click += (_, _) => ToggleReminderPanel();
            _reminderTip.SetToolTip(_reminderBell, "Reminders");
            AddTopBarItem(_reminderBell, 15);
        }

        var role = new StatusPill { Text = _presenter.RoleName, Tone = PillTone.Neutral };
        role.Margin = new Padding(
            LogicalToDeviceUnits(Theme.SpaceXs),
            (barHeight - role.Height) / 2,
            LogicalToDeviceUnits(Theme.SpaceXs), 0);
        AddTopBarItem(role, 20);

        var signOut = new LinkLabel
        {
            AutoSize = false,
            Height = barHeight - LogicalToDeviceUnits(Theme.SpaceXs),
            Font = Theme.Body,
            ForeColor = Theme.Primary,
            LinkColor = Theme.Primary,
            Text = "Sign out",
            TextAlign = ContentAlignment.MiddleLeft
        };
        signOut.Margin = new Padding(LogicalToDeviceUnits(Theme.SpaceMd), (barHeight - signOut.Height) / 2, 0, 0);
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

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        FitDisplayName();
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        RefreshReminders(force: true);
    }

    /// <summary>
    /// Refreshes the badge and the panel's rows together, from one read. Navigation throttles it,
    /// because it runs the same uncapped reminder query the Actions screen does; a dismissal on that
    /// screen forces it through.
    /// </summary>
    private void RefreshReminders(bool force = false)
    {
        if (_reminderBell is null || _reminders is null) return;
        if (!force && DateTime.UtcNow - _reminderCountAtUtc < ReminderRefreshInterval) return;
        AsyncUiEvent.Run(this, ReloadRemindersAsync, "The reminders could not be refreshed.");
    }

    private async Task ReloadRemindersAsync()
    {
        if (_reminders is not { } service) return;
        _reminderCountAtUtc = DateTime.UtcNow;

        var result = await service.LoadAsync();
        if (IsDisposed) return;

        var inbox = result.Ok ? result.Value : null;
        _reminderInbox = inbox;
        if (_reminderBell is not { IsDisposed: false } bell) return;

        bell.Count = inbox?.Items.Count ?? 0;
        _reminderTip.SetToolTip(bell, inbox is null
            ? result.Message
            : bell.Count == 0 ? "Reminders: none" : $"Reminders: {bell.Count}. Click to see them.");
    }

    /// <summary>
    /// The bell drops the reminder panel down instead of jumping to the screen, so the newest reminders
    /// can be read where the person already is. The short guard swallows the click that dismissed an
    /// open panel; without it that same click would reopen it and the bell would feel unresponsive.
    /// </summary>
    private void ToggleReminderPanel()
    {
        if (_reminderBell is null) return;
        if (DateTime.UtcNow - _bellPopupClosedAtUtc < TimeSpan.FromMilliseconds(250)) return;
        if (_reminderPopup is { IsDisposed: false } open)
        {
            open.Close();
            return;
        }

        AsyncUiEvent.Run(this, OpenReminderPanelAsync, "The reminders could not be opened.");
    }

    private async Task OpenReminderPanelAsync()
    {
        if (_reminderBell is not { IsDisposed: false } bell || _reminders is null) return;
        if (DateTime.UtcNow - _reminderCountAtUtc >= ReminderRefreshInterval)
            await ReloadRemindersAsync();
        if (IsDisposed || bell.IsDisposed) return;

        // Before the first read lands there is nothing to list, so fall back to the screen itself.
        if (_reminderInbox is not { } inbox)
        {
            _sidebar.SelectKey("actions");
            return;
        }

        var popup = new ReminderPopup(inbox) { Name = "reminderPanel" };
        popup.ReminderChosen += (_, item) => OpenReminder(item.Signature);
        popup.OpenActionsRequested += (_, _) => _sidebar.SelectKey("actions");
        popup.FormClosed += (_, _) =>
        {
            _bellPopupClosedAtUtc = DateTime.UtcNow;
            if (ReferenceEquals(_reminderPopup, popup)) _reminderPopup = null;
        };

        _reminderPopup = popup;
        popup.ShowBelow(bell, this);
    }

    private void OpenReminder(string signature)
    {
        _pendingReminderSignature = signature;
        _sidebar.SelectKey("actions");
        ApplyPendingReminder();
    }

    /// <summary>
    /// Selects the reminder the panel asked for as soon as the screen has rows. The screen loads after it
    /// is shown, so the first attempt can arrive before the list exists; InboxChanged brings it back.
    /// </summary>
    private void ApplyPendingReminder()
    {
        if (_pendingReminderSignature is not { } signature) return;
        if (_actionsView is not { IsDisposed: false } view) return;
        if (view.SelectReminder(signature)) _pendingReminderSignature = null;
    }

    /// <summary>
    /// Lets the user name size to its text. Only when the top bar cannot hold the full name does
    /// the label switch to a fixed width with an ellipsis; the full text stays in the tooltip.
    /// </summary>
    private void FitDisplayName()
    {
        if (_sizingDisplayName || IsDisposed || string.IsNullOrEmpty(_displayName.Text)) return;
        _sizingDisplayName = true;
        try
        {
            var barHeight = LogicalToDeviceUnits(Theme.ControlHeight);
            var otherWidth = _topBarRight.Controls.Cast<Control>()
                .Where(control => control != _displayName && control.Visible)
                .Sum(control => control.Width + control.Margin.Horizontal);
            var available = _topBar.ClientSize.Width - _screenTitle.Width
                - LogicalToDeviceUnits(Theme.SpaceMd * 2) - otherWidth;

            if (available > 0 && available < _displayNamePreferredWidth)
            {
                _displayName.AutoEllipsis = true;
                _displayName.AutoSize = false;
                _displayName.Width = available;
            }
            else
            {
                _displayName.AutoSize = true;
                _displayName.AutoEllipsis = false;
            }

            _displayName.Margin = new Padding(
                LogicalToDeviceUnits(Theme.SpaceSm),
                Math.Max(0, (barHeight - _displayName.Height) / 2),
                LogicalToDeviceUnits(Theme.SpaceMd), 0);
        }
        finally
        {
            _sizingDisplayName = false;
        }
    }

    public event EventHandler? SignOutRequested;

    /// <summary>Raised when the signed-in name in the top bar is clicked; the host opens the account.</summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Action? AccountRequested { get; set; }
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

    public void ShowDeal(Guid dealId)
    {
        _pendingDealId = dealId;
        _sidebar.SelectKey("deals");
    }

    public void ShowLead(Guid leadId)
    {
        _pendingLeadId = leadId;
        _sidebar.SelectKey("parcel-map");
    }

    /// <summary>Opens the Campaigns screen with a draft started from a dashboard row.</summary>
    public void StartCampaignFromDashboard(BiCampaignSeed seed)
    {
        _pendingCampaignSeed = seed;
        _sidebar.SelectKey("campaigns");
    }

    private void BuildLayout()
    {
        var pad = LogicalToDeviceUnits(Theme.SpaceMd);
        var barPad = LogicalToDeviceUnits((Theme.TopBarHeight - Theme.ControlHeight) / 2);

        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.SidebarWidth)));
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.TopBarHeight)));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 0F));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.StatusStripHeight)));

        _screenTitle.UseMnemonic = false;
        _screenTitle.Margin = new Padding(pad, 0, pad, 0);
        _topBarRight.Dock = DockStyle.Fill;
        _topBarRight.Margin = new Padding(0, 0, pad, 0);
        _topBarRight.Padding = new Padding(0, barPad, 0, barPad);

        // Two rows: the bar itself and a 1 px divider that spans BOTH columns, so the
        // border reaches the right edge even with the cluster in the AutoSize column.
        _topBar.ColumnCount = 2;
        _topBar.RowCount = 2;
        _topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _topBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _topBar.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(1)));
        _topBar.Controls.Add(_screenTitle, 0, 0);
        _topBar.Controls.Add(_topBarRight, 1, 0);
        var divider = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Border,
            Margin = Padding.Empty,
            Padding = Padding.Empty
        };
        _topBar.Controls.Add(divider, 0, 1);
        // The span must be applied while the control is in the TableLayoutPanel and the panel
        // must re-measure afterwards; otherwise the divider stops at the title column.
        _topBar.SetColumnSpan(divider, 2);
        _topBar.PerformLayout();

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

        // One canonical accepted M2 layout: the navy sidebar spans all four rows in
        // column 0; every other shell region lives in column 1, rows 0..3.
        _root.SetRowSpan(_sidebar, 4);
        _root.SetCellPosition(_sidebar, new TableLayoutPanelCellPosition(0, 0));
        _root.SetCellPosition(_topBar, new TableLayoutPanelCellPosition(1, 0));
        _root.SetCellPosition(_readOnly, new TableLayoutPanelCellPosition(1, 1));
        _root.SetCellPosition(_overlay, new TableLayoutPanelCellPosition(1, 2));
        _root.SetCellPosition(_statusBar, new TableLayoutPanelCellPosition(1, 3));
        _root.Controls.Add(_topBar, 1, 0);
        _root.Controls.Add(_readOnly, 1, 1);
        _root.Controls.Add(_sidebar, 0, 0);
        _root.Controls.Add(_overlay, 1, 2);
        _root.Controls.Add(_statusBar, 1, 3);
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

        _actionsView = null;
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
        if (view is DealsView dealsView && _pendingDealId is { } dealId)
        {
            dealsView.ShowDealSelection = dealId;
            _pendingDealId = null;
        }
        if (key == "parcel-map" && _pendingLeadId is { } leadId && view is ParcelMapView leadMap)
        {
            leadMap.PendingLeadId = leadId;
            _pendingLeadId = null;
        }
        if (key == "campaigns" && _pendingCampaignSeed is { } campaignSeed
            && view is CampaignsView campaignsView)
        {
            campaignsView.PendingCampaignSeed = campaignSeed;
            _pendingCampaignSeed = null;
        }
        if (view is BusinessIntelligenceView intelligenceView)
        {
            // A row click opens the record on the screen that already owns it. An Agent has no
            // deals module, so those rows simply stay closed instead of offering a dead hand-off.
            intelligenceView.OpenLeadRequested = _visibleKeys.Contains("parcel-map") ? ShowLead : null;
            intelligenceView.OpenDealRequested = _visibleKeys.Contains("deals") ? ShowDeal : null;
            // The campaign hand-off exists only where the screen that continues it does.
            intelligenceView.CreateCampaignRequested =
                _visibleKeys.Contains("campaigns") ? StartCampaignFromDashboard : null;
        }

        if (view is ActionsView actionsView)
        {
            _actionsView = actionsView;
            // A hand-off exists only where its screen does: an Agent has no Deals module, so the row
            // says so instead of offering a link that cannot open.
            actionsView.ShowContactRequested = _visibleKeys.Contains("contacts") ? ShowContact : null;
            actionsView.ShowDealRequested = _visibleKeys.Contains("deals") ? ShowDeal : null;
            actionsView.ShowParcelRequested = _visibleKeys.Contains("parcel-map") ? ShowParcelOnMap : null;
            actionsView.InboxChanged += (_, _) =>
            {
                RefreshReminders(force: true);
                ApplyPendingReminder();
            };
        }

        _screenTitle.Text = _presenter.TitleFor(key);
        _content.Controls.Add(view);
        _overlay.SetContent();
        RefreshReminders();
    }
}
