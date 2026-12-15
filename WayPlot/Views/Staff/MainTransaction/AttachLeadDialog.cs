using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;

namespace WayPlot.Views.Staff.MainTransaction;

public partial class AttachLeadDialog : DialogBase
{
    private readonly System.Windows.Forms.Timer _searchTimer;
    private int _searchToken;

    public AttachLeadDialog()
    {
        Heading = "Attach a contact to this parcel";
        Text = "Attach lead";

        txtSearch = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Search name, phone or email"
        };
        btnSearch = Theme.CreateButton("Search", ButtonKind.Secondary);

        colName = new ColumnHeader { Text = "Contact", Width = LogicalToDeviceUnits(220) };
        colPhone = new ColumnHeader { Text = "Phone", Width = LogicalToDeviceUnits(150) };
        colEmail = new ColumnHeader { Text = "Email", Width = LogicalToDeviceUnits(160) };
        listContacts = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            BorderStyle = BorderStyle.FixedSingle,
            MinimumSize = new Size(0, LogicalToDeviceUnits(220))
        };
        listContacts.Columns.AddRange([colName, colPhone, colEmail]);

        lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            Text = "Loading contacts...",
            TextAlign = ContentAlignment.MiddleLeft
        };

        // The search box and its action share one row; everything else fills its own FieldRow.
        var searchHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        searchHost.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        searchHost.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        searchHost.RowStyles.Add(new RowStyle(SizeType.Absolute, LogicalToDeviceUnits(Theme.ControlHeight)));
        searchHost.Controls.Add(txtSearch, 0, 0);
        searchHost.Controls.Add(btnSearch, 1, 0);

        var section = new FormSection("Contact search");
        section.AddRows([
            new FieldRow(searchHost) { LabelText = "Search" },
            new FieldRow(listContacts) { LabelText = "Contacts" },
            new FieldRow(lblStatus) { LabelText = "Status" }
        ]);
        AddSection(section);

        btnCancel = AddFooterButton("Cancel", false, DialogResult.Cancel);
        // Attaching only reports status; it does not close the dialog, so the button stays None.
        btnAttach = AddFooterButton("Attach lead", true, DialogResult.None);
        AcceptButton = btnAttach;
        CancelButton = btnCancel;

        _searchTimer = new System.Windows.Forms.Timer { Interval = 350 };
        btnSearch.Click += (_, _) => _ = RunHandlerAsync(SearchAsync, "Could not search contacts. Try again.");
        btnAttach.Click += (_, _) => _ = RunHandlerAsync(AttachAsync, "Could not attach the contact. Try again.");
        txtSearch.TextChanged += (_, _) => { _searchTimer.Stop(); _searchTimer.Start(); };
        txtSearch.TextChanged += txtSearch_TextChanged;
        txtSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter) return;
            e.SuppressKeyPress = true;
            _searchTimer.Stop();
            _ = RunHandlerAsync(SearchAsync, "Could not search contacts. Try again.");
        };
        _searchTimer.Tick += (_, _) =>
        {
            _searchTimer.Stop();
            _ = RunHandlerAsync(SearchAsync, "Could not search contacts. Try again.");
        };
        Shown += (_, _) => _ = RunHandlerAsync(SearchAsync, "Could not search contacts. Try again.");
        listContacts.Resize += (_, _) => FitColumns();
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<string?, Task<ServiceResult<IReadOnlyList<ContactListItem>>>>? SearchHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Guid, Task<ServiceResult<LeadDto>>>? SaveHandler { get; set; }

    private async Task SearchAsync()
    {
        var token = ++_searchToken;
        if (SearchHandler is null) return;

        btnSearch.Enabled = false;
        try
        {
            var result = await SearchHandler(txtSearch.Text);
            if (IsDisposed || token != _searchToken) return;
            if (!result.Ok || result.Value is null)
            {
                ShowStatus(result.Message, true);
                return;
            }

            listContacts.BeginUpdate();
            listContacts.Items.Clear();
            foreach (var contact in result.Value)
            {
                var item = new ListViewItem(contact.FullName) { Tag = contact.Id };
                item.SubItems.Add(Dash(contact.Phone));
                item.SubItems.Add(Dash(contact.Email));
                listContacts.Items.Add(item);
            }
            listContacts.EndUpdate();
            FitColumns();
            ShowStatus(result.Value.Count == 0
                ? "No contacts found."
                : result.Value.Count == 1 ? "1 contact found." : $"{result.Value.Count} contacts found.", false);
        }
        finally
        {
            if (!IsDisposed && token == _searchToken)
                btnSearch.Enabled = true;
        }
    }

    private async Task AttachAsync()
    {
        if (SaveHandler is null) return;
        if (listContacts.SelectedItems.Count == 0 || listContacts.SelectedItems[0].Tag is not Guid contactId)
        {
            ShowStatus("Select a contact.", true);
            return;
        }

        btnAttach.Enabled = false;
        try
        {
            var result = await SaveHandler(contactId);
            if (IsDisposed) return;
            ShowStatus(result.Message, !result.Ok);
        }
        finally
        {
            if (!IsDisposed) btnAttach.Enabled = true;
        }
    }

    private async Task RunHandlerAsync(Func<Task> action, string failureMessage)
    {
        try
        {
            await action();
        }
        catch (Exception)
        {
            if (!IsDisposed)
                ShowStatus(failureMessage, true);
        }
    }

    private void FitColumns()
    {
        colName.Width = LogicalToDeviceUnits(220);
        colPhone.Width = LogicalToDeviceUnits(150);
        colEmail.Width = Math.Max(LogicalToDeviceUnits(160),
            listContacts.ClientSize.Width - colName.Width - colPhone.Width);
    }

    private void ShowStatus(string text, bool isError)
    {
        if (IsDisposed) return;
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.TextMuted;
    }

    private static string Dash(string? text) => string.IsNullOrWhiteSpace(text) ? "—" : text;

    private void txtSearch_TextChanged(object? sender, EventArgs e)
    {

    }
}
