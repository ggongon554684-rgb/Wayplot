using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.Presenters;
using WayPlot.UI;

namespace WayPlot.Views;

/// <summary>
/// Read-only replacement for the pipeline board. Shows every lead with the stage it is in,
/// a per-stage count, and stage configuration for Tenant Admins.
/// </summary>
public partial class PipelineSummaryView : UserControl, IPipelineSummaryView
{
    private readonly ToolTip _tooltip;
    private PipelineSummaryPresenter? _presenter;
    private bool _onLoadFired;
    private bool _initialLoadStarted;
    private int _filterLoading;

    public PipelineSummaryView()
    {
        InitializeComponent();
        components ??= new Container();
        _tooltip = new ToolTip(components);
        ApplyTheme();

        btnRefresh.Click += (_, _) => AsyncUiEvent.Run(
            this, () => RunWithBusyState(ReloadAsync), "Could not refresh the pipeline summary. Try again.");
        btnConfigureStages.Click += (_, _) => AsyncUiEvent.Run(
            this, ConfigureStagesAsync, "Could not open pipeline stage settings. Reload and try again.");
        chkClosed.CheckedChanged += (_, _) => AsyncUiEvent.Run(
            this, () => RunWithBusyState(ReloadAsync), "Could not refresh the pipeline summary. Try again.");
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            AsyncUiEvent.Run(this, () => RunWithBusyState(ReloadAsync), "Could not search the pipeline. Try again.");
        };
        cboParcel.SelectedIndexChanged += (_, _) => AsyncUiEvent.Run(this, FilterChangedAsync, "Could not filter the pipeline. Try again.");
        cboAgent.SelectedIndexChanged += (_, _) => AsyncUiEvent.Run(this, FilterChangedAsync, "Could not filter the pipeline. Try again.");
        listLeads.DoubleClick += (_, _) => OpenSelectedContact();
        listLeads.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            OpenSelectedContact();
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid>? ShowContactRequested { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PipelineSummaryPresenter? Presenter
    {
        get => _presenter;
        set
        {
            _presenter = value;
            if (value is not null) ApplyRoleActions();
            // OnLoad can run before the presenter is handed over; start the one-time load either way.
            if (_onLoadFired && value is not null)
                _ = RunUiAsync(EnsureInitialLoadAsync);
        }
    }

    protected override async void OnLoad(EventArgs e)
    {
        _onLoadFired = true;
        try
        {
            base.OnLoad(e);
            if (!DesignMode)
                await RunUiAsync(EnsureInitialLoadAsync);
        }
        catch (Exception ex)
        {
            AppLog.Error("PipelineSummaryView.OnLoad", ex);
            if (!IsDisposed) ShowStatus("The pipeline summary could not be loaded. Try again.", true);
        }
    }

    private async Task RunUiAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            AppLog.Error("PipelineSummaryView.RunUiAsync", ex);
            if (!IsDisposed) ShowStatus("The action could not be completed. Try again.", true);
        }
    }

    private async Task EnsureInitialLoadAsync()
    {
        if (_initialLoadStarted || _presenter is null || DesignMode || IsDisposed) return;
        _initialLoadStarted = true;
        await LoadFiltersAsync();
        await ReloadAsync();
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Page;
        Font = Theme.Body;
        pnlHeader.BackColor = Color.White;
        pnlFilters.BackColor = Color.White;
        pnlSummary.BackColor = Color.White;
        lblTitle.Font = Theme.Title;
        lblTitle.ForeColor = Theme.Navy;
        lblSubtitle.Font = Theme.Small;
        lblSubtitle.ForeColor = Theme.Muted;
        foreach (var label in new[] { lblSearch, lblParcel, lblAgent, lblStageHeading })
        {
            label.Font = label == lblStageHeading ? Theme.BodyBold : Theme.Small;
            label.ForeColor = Theme.Muted;
        }
        lblStatus.Font = Theme.Small;
        lblStatus.ForeColor = Theme.Muted;
        ButtonStyle.Apply(btnRefresh, primary: false);
        ButtonStyle.Apply(btnConfigureStages, primary: false);
        _tooltip.SetToolTip(chkClosed, "Uncheck to hide leads closed or lost more than 30 days ago.");
        _tooltip.SetToolTip(btnRefresh, "Reload the current filters.");
    }

    private void ApplyRoleActions()
    {
        var admin = _presenter?.IsAdmin == true;
        lblAgent.Visible = admin;
        cboAgent.Visible = admin;
        btnConfigureStages.Visible = admin;
        if (!admin)
            _tooltip.SetToolTip(btnConfigureStages, "Only a Tenant Admin can change pipeline stages.");
    }

    private async Task LoadFiltersAsync()
    {
        if (_presenter is null || IsDisposed) return;
        _filterLoading++;
        try
        {
            var parcels = await _presenter.ParcelsAsync();
            if (!IsDisposed && parcels.Ok && parcels.Value is not null)
            {
                cboParcel.Items.Clear();
                cboParcel.Items.Add(new ParcelChoice(Guid.Empty, "All parcels"));
                foreach (var parcel in parcels.Value)
                    cboParcel.Items.Add(new ParcelChoice(parcel.Id, parcel.Label));
                cboParcel.SelectedIndex = 0;
            }
            else if (!IsDisposed)
            {
                ShowStatus(parcels.Message, true);
            }

            if (_presenter.IsAdmin)
            {
                var staff = await _presenter.StaffAsync();
                if (!IsDisposed && staff.Ok && staff.Value is not null)
                {
                    cboAgent.Items.Clear();
                    cboAgent.Items.Add(new StaffListItem(Guid.Empty, "", "All agents", "", null, true, 0, 0));
                    foreach (var member in staff.Value.Where(item => item.Role == Roles.Agent && item.IsActive))
                        cboAgent.Items.Add(member);
                    cboAgent.SelectedIndex = 0;
                }
                else if (!IsDisposed)
                {
                    ShowStatus(staff.Message, true);
                }
            }
        }
        finally
        {
            _filterLoading--;
        }
    }

    private async Task FilterChangedAsync()
    {
        if (_filterLoading > 0 || _presenter is null) return;
        await RunWithBusyState(ReloadAsync);
    }

    private async Task RunWithBusyState(Func<Task> action)
    {
        SetRefreshBusy(true);
        try
        {
            await action();
        }
        finally
        {
            if (!IsDisposed) SetRefreshBusy(false);
        }
    }

    /// <summary>Mutes Refresh while a load is running and explains why it cannot be clicked.</summary>
    private void SetRefreshBusy(bool busy)
    {
        ButtonStyle.ApplyAvailability(
            [new ButtonAvailability(btnRefresh, true, !busy,
                busy ? "Wait for the summary to finish loading." : "Reload the current filters.", false)],
            _tooltip);
    }

    private async Task ReloadAsync()
    {
        if (_presenter is null || IsDisposed) return;
        var parcelId = cboParcel.SelectedItem is ParcelChoice parcel && parcel.Id != Guid.Empty ? parcel.Id : (Guid?)null;
        var staffId = _presenter.IsAdmin && cboAgent.SelectedItem is StaffListItem member && member.Id != Guid.Empty
            ? member.Id : (Guid?)null;
        await _presenter.LoadAsync(new PipelineFilter(
            parcelId, staffId, txtSearch.Text.Trim(), chkClosed.Checked));
    }

    public void ShowSummary(PipelineBoardDto board)
    {
        if (IsDisposed) return;
        flowStages.SuspendLayout();
        flowStages.Controls.Clear();
        foreach (var column in board.Columns)
        {
            var chip = new Label
            {
                AutoSize = true,
                Text = $"{column.StageName}: {column.TotalCount}",
                AccessibleName = $"{column.StageName}: {column.TotalCount} leads",
                Margin = new Padding(6, 0, 10, 0),
                Font = Theme.Small
            };
            flowStages.Controls.Add(chip);
        }
        flowStages.ResumeLayout();

        listLeads.BeginUpdate();
        listLeads.Items.Clear();
        foreach (var column in board.Columns)
        {
            foreach (var card in column.Cards)
            {
                var item = new ListViewItem(new[]
                {
                    card.StageName,
                    card.ContactName,
                    card.ParcelLabel,
                    card.AgentName ?? "-",
                    card.DaysInStage.ToString(),
                    card.LastActivityAt.ToLocalTime().ToString("g"),
                    card.HasPendingClosedRequest ? "Requested" : "-",
                    card.DealStatus?.ToString() ?? "-"
                })
                {
                    Tag = card.ContactId
                };
                listLeads.Items.Add(item);
            }
        }
        listLeads.EndUpdate();
    }

    public void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? ColorTranslator.FromHtml("#8F2A1B") : Theme.Muted;
    }

    private async Task ConfigureStagesAsync()
    {
        if (_presenter is null || !_presenter.IsAdmin) return;
        var snapshot = await _presenter.GetPipelineStagesForAdminAsync();
        if (!snapshot.Ok || snapshot.Value is null)
        {
            ShowStatus(snapshot.Message, true);
            return;
        }

        using var dialog = new PipelineStagesDialog(snapshot.Value, _presenter.SavePipelineStagesAsync);
        if (dialog.ShowDialog(FindForm()) != DialogResult.OK) return;
        ShowStatus("Pipeline stages saved.", false);
        await RunWithBusyState(ReloadAsync);
    }

    private void OpenSelectedContact()
    {
        if (listLeads.SelectedItems.Count == 0 || listLeads.SelectedItems[0].Tag is not Guid contactId)
            return;
        ShowContactRequested?.Invoke(contactId);
    }

    private sealed record ParcelChoice(Guid Id, string Label)
    {
        public override string ToString() => Label;
    }
}
