using System.ComponentModel;
using System.Diagnostics;
using System.Security;
using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.Common;

public partial class DocumentsDialog : DialogBase
{
    private readonly ToolTip _toolTip = new();
    private IReadOnlyList<DocumentListItem> _documents = [];
    private DocumentTargetKind _target;
    private bool _canAdd;
    private string? _addUnavailableReason;
    private string? _loadError;
    private bool _canRemove;
    private bool _busy;

    public DocumentsDialog()
    {
        components = new Container();
        Heading = "Documents";
        Text = "Documents";

        cboType = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            FormattingEnabled = true,
            Font = Theme.Body
        };
        listDocuments = new ListView
        {
            Dock = DockStyle.Fill,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = false,
            UseCompatibleStateImageBehavior = false,
            View = View.Details,
            Font = Theme.Body,
            BackColor = Theme.Surface,
            ForeColor = Theme.Text
        };
        colType = new ColumnHeader { Text = "Type" };
        colFileName = new ColumnHeader { Text = "File name" };
        colSize = new ColumnHeader { Text = "Size" };
        colUploader = new ColumnHeader { Text = "Uploaded by" };
        colUploaded = new ColumnHeader { Text = "Uploaded" };
        listDocuments.Columns.AddRange([colType, colFileName, colSize, colUploader, colUploaded]);

        lblStatus = new Label
        {
            AutoSize = true,
            Text = "Loading documents...",
            UseMnemonic = false,
            ForeColor = Theme.Muted
        };

        var section = new FormSection("Attached documents");
        section.AddRow(new FieldRow(cboType) { LabelText = "Document type" });
        var listRow = new FieldRow(listDocuments)
        {
            LabelText = "Documents",
            AutoSize = false,
            MinimumSize = new Size(0, LogicalToDeviceUnits(260))
        };
        section.AddRow(listRow);
        section.RowStyles[section.RowCount - 1] = new RowStyle(SizeType.Percent, 100F);
        section.AddRow(new FieldRow(lblStatus));
        AddSection(section);

        btnAdd = AddFooterButton("Add...", true, DialogResult.None);
        btnOpen = AddFooterButton("Open", false, DialogResult.None);
        btnSaveAs = AddFooterButton("Save as...", false, DialogResult.None);
        btnRemove = AddFooterButton("Remove", false, DialogResult.None);
        btnClose = AddFooterButton("Close", false, DialogResult.None);

        cboType.SelectedIndexChanged += (_, _) => UpdateActions();
        cboType.Format += (_, args) =>
        {
            if (args.ListItem is DocumentType type)
                args.Value = EnumText.Pretty(type);
        };
        listDocuments.SelectedIndexChanged += (_, _) => UpdateActions();
        listDocuments.Resize += (_, _) => FitColumns();
        btnAdd.Click += (_, _) => AsyncUiEvent.Run(this, AddAsync, "Could not add document. Try again.");
        btnOpen.Click += (_, _) => AsyncUiEvent.Run(this, OpenAsync, "Could not open document. Try again.");
        btnSaveAs.Click += (_, _) => AsyncUiEvent.Run(this, SaveAsAsync, "Could not save document. Try again.");
        btnRemove.Click += (_, _) => AsyncUiEvent.Run(this, RemoveAsync, "Could not remove document. Try again.");
        btnClose.Click += (_, _) => Close();
        UpdateActions();
        FitToContent();
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DocumentTargetKind Target
    {
        get => _target;
        set
        {
            _target = value;
            PopulateTypes();
        }
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Task<ServiceResult<IReadOnlyList<DocumentListItem>>>>? LoadHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DocumentType, string, byte[], Task<ServiceResult<DocumentListItem>>>? AddHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Guid, Task<ServiceResult<DocumentContent>>>? OpenHandler { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<Guid, Task<ServiceResult<bool>>>? RemoveHandler { get; set; }

    public void SetAccess(bool canAdd, string? addUnavailableReason, bool canRemove)
    {
        _canAdd = canAdd;
        _addUnavailableReason = addUnavailableReason;
        _canRemove = canRemove;
        btnRemove.Visible = canRemove;
        UpdateActions();
    }

    public async Task LoadAsync()
    {
        if (LoadHandler is null)
        {
            SetStatus("Documents could not be loaded.", true);
            return;
        }

        _busy = true;
        UpdateActions();
        try
        {
            var result = await LoadHandler();
            if (!result.Ok || result.Value is null)
            {
                _documents = [];
                listDocuments.Items.Clear();
                _loadError = result.Message;
                SetStatus(result.Message, true);
                return;
            }

            _loadError = null;
            _documents = result.Value;
            RenderDocuments();
            SetStatus(_documents.Count == 0 ? "No documents are attached." : $"{_documents.Count} document(s).", false);
        }
        finally
        {
            _busy = false;
            UpdateActions();
        }
    }

    private void RenderDocuments()
    {
        listDocuments.BeginUpdate();
        listDocuments.Items.Clear();
        foreach (var document in _documents)
        {
            var item = new ListViewItem(EnumText.Pretty(document.Type)) { Tag = document.Id };
            item.SubItems.Add(document.FileName);
            item.SubItems.Add($"{document.SizeBytes:N0} bytes");
            item.SubItems.Add(document.UploadedByName ?? "Unknown");
            item.SubItems.Add(document.UploadedAtLocal.ToString("g", System.Globalization.CultureInfo.CurrentCulture));
            listDocuments.Items.Add(item);
        }
        listDocuments.EndUpdate();
        FitColumns();
        UpdateActions();
    }

    private void PopulateTypes()
    {
        if (cboType is null)
            return;

        cboType.BeginUpdate();
        cboType.Items.Clear();
        var types = _target == DocumentTargetKind.Deal
            ? new[] { DocumentType.Contract, DocumentType.DeedOfSale, DocumentType.BuyerId, DocumentType.Receipt }
            : new[] { DocumentType.Title, DocumentType.TaxDeclaration };
        cboType.Items.AddRange(types.Cast<object>().ToArray());
        cboType.SelectedIndex = types.Length == 0 ? -1 : 0;
        cboType.EndUpdate();
        Heading = _target == DocumentTargetKind.Deal ? "Deal documents" : "Parcel documents";
        UpdateActions();
    }

    private void FitColumns()
    {
        if (listDocuments.Columns.Count < 5)
            return;

        colType.Width = LogicalToDeviceUnits(110);
        colSize.Width = LogicalToDeviceUnits(100);
        colUploader.Width = LogicalToDeviceUnits(150);
        colUploaded.Width = LogicalToDeviceUnits(160);
        var used = colType.Width + colSize.Width + colUploader.Width + colUploaded.Width;
        colFileName.Width = Math.Max(0,
            listDocuments.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - used);
    }

    private async Task AddAsync()
    {
        if (!_canAdd || AddHandler is null)
            return;

        var pattern = "*.pdf;*.jpg;*.jpeg;*.png";
        using var dialog = new OpenFileDialog
        {
            Filter = $"Documents ({pattern})|{pattern}",
            Multiselect = false,
            Title = "Add document"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;

        _busy = true;
        UpdateActions();
        try
        {
            var filePath = dialog.FileName;
            long fileLength;
            try
            {
                fileLength = new FileInfo(filePath).Length;
            }
            catch (Exception ex) when (IsFileAccessException(ex))
            {
                SetStatus("The selected document could not be read.", true);
                return;
            }
            if (!DocumentFileRules.IsSizeAllowed(fileLength))
            {
                SetStatus("Choose a non-empty document no larger than 5 MB.", true);
                return;
            }

            byte[] bytes;
            try
            {
                bytes = await File.ReadAllBytesAsync(filePath);
            }
            catch (Exception ex) when (IsFileAccessException(ex))
            {
                SetStatus("The selected document could not be read.", true);
                return;
            }

            if (!DocumentFileRules.IsSizeAllowed(bytes.Length))
            {
                SetStatus("Choose a non-empty document no larger than 5 MB.", true);
                return;
            }

            var result = await AddHandler((DocumentType)cboType.SelectedItem!, Path.GetFileName(filePath), bytes);
            if (!result.Ok)
            {
                SetStatus(result.Message, true);
                return;
            }

            SetStatus("Document added.", false);
            await LoadAsync();
        }
        finally
        {
            _busy = false;
            UpdateActions();
        }
    }

    private async Task OpenAsync()
    {
        if (SelectedDocumentId is not { } documentId || OpenHandler is null)
            return;

        _busy = true;
        UpdateActions();
        try
        {
            var result = await OpenHandler(documentId);
            if (!result.Ok || result.Value is null)
            {
                SetStatus(result.Message, true);
                return;
            }

            var extension = ExtensionForContentType(result.Value.ContentType);
            if (extension is null)
            {
                SetStatus("This document has an unsupported content type.", true);
                return;
            }

            var tempPath = DocumentTempFiles.CreatePath(extension);
            await File.WriteAllBytesAsync(tempPath, result.Value.Bytes);
            using var process = Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true });
            if (process is null)
            {
                SetStatus("No default application is available for this document type.", true);
                return;
            }
            SetStatus("Document opened with the default application.", false);
        }
        catch (Exception ex) when (
            IsFileAccessException(ex) || ex is InvalidOperationException or Win32Exception)
        {
            SetStatus("The document could not be opened with the default application.", true);
        }
        finally
        {
            _busy = false;
            UpdateActions();
        }
    }

    private async Task SaveAsAsync()
    {
        if (SelectedDocumentId is not { } documentId || OpenHandler is null)
            return;

        _busy = true;
        UpdateActions();
        try
        {
            var result = await OpenHandler(documentId);
            if (!result.Ok || result.Value is null)
            {
                SetStatus(result.Message, true);
                return;
            }

            var extension = ExtensionForContentType(result.Value.ContentType);
            if (extension is null)
            {
                SetStatus("This document has an unsupported content type.", true);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                AddExtension = true,
                DefaultExt = extension.TrimStart('.'),
                FileName = DocumentFileRules.CleanFileName(result.Value.FileName),
                Filter = $"Document (*{extension})|*{extension}",
                Title = "Save document as"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                await File.WriteAllBytesAsync(dialog.FileName, result.Value.Bytes);
                SetStatus("Document saved.", false);
            }
            catch (Exception ex) when (IsFileAccessException(ex))
            {
                SetStatus("The document could not be saved to that location.", true);
            }
        }
        finally
        {
            _busy = false;
            UpdateActions();
        }
    }

    private async Task RemoveAsync()
    {
        if (!_canRemove || SelectedDocumentId is not { } documentId || RemoveHandler is null)
            return;
        if (MessageBox.Show(
                this,
                "Remove this document?",
                "Remove document",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var result = await RemoveHandler(documentId);
        SetStatus(result.Message, !result.Ok);
        if (result.Ok)
            await LoadAsync();
    }

    private void UpdateActions()
    {
        if (btnAdd is null)
            return;

        var selected = SelectedDocumentId is not null;
        var countLimitReached = _documents.Count >= DocumentFileRules.MaxDocumentsPerTarget;
        var addReason = _loadError
            ?? (!_canAdd
                ? _addUnavailableReason ?? "Your role cannot add documents."
                : countLimitReached
                ? $"A target can have at most {DocumentFileRules.MaxDocumentsPerTarget} documents."
                : _busy
                    ? "Wait for the current document operation to finish."
                    : cboType.SelectedItem is null ? "Choose a document type." : null);

        ButtonStyle.ApplyAvailability(
        [
            new ButtonAvailability(btnAdd, true, addReason is null, addReason, Primary: true),
            new ButtonAvailability(btnOpen, true, selected && !_busy,
                selected ? _busy ? "Wait for the current document operation to finish." : null
                    : "Select a document first.", Primary: false),
            new ButtonAvailability(btnSaveAs, true, selected && !_busy,
                selected ? _busy ? "Wait for the current document operation to finish." : null
                    : "Select a document first.", Primary: false),
            new ButtonAvailability(btnRemove, _canRemove, selected && !_busy,
                selected ? _busy ? "Wait for the current document operation to finish." : null
                    : "Select a document first.", Primary: false)
        ], _toolTip);
    }

    private Guid? SelectedDocumentId =>
        listDocuments.SelectedItems.Count == 1 && listDocuments.SelectedItems[0].Tag is Guid id ? id : null;

    private void SetStatus(string text, bool isError)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Theme.ErrorText : Theme.Muted;
    }

    private static string? ExtensionForContentType(string contentType) => contentType switch
    {
        "application/pdf" => ".pdf",
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        _ => null
    };

    private static bool IsFileAccessException(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or SecurityException or PathTooLongException;
}
