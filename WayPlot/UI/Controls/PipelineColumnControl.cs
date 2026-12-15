using System.ComponentModel;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts.Staff.MainTransaction;

namespace WayPlot.UI.Controls;

public partial class PipelineColumnControl : UserControl
{
    public PipelineColumnControl()
    {
        InitializeComponent();
        ApplyTheme();
        cards.SizeChanged += (_, _) => FitCards();
        AllowDrop = true;
        DragEnter += (_, args) => args.Effect = args.Data?.GetDataPresent(typeof(Guid)) == true
            ? DragDropEffects.Move : DragDropEffects.None;
        DragDrop += (_, args) =>
        {
            if (args.Data?.GetData(typeof(Guid)) is Guid leadId)
                LeadDropped?.Invoke(leadId, StageKey);
        };
    }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StageKey { get; private set; } = "";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string StageName { get; private set; } = "";

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<Guid, string>? LeadDropped { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<LeadCardDto>? CardSelected { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Action<LeadCardDto>? MoveRequested { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<LeadCardDto, Task<IReadOnlyList<LeadMoveOptionDto>>>? DragStarting { get; set; }

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToolTip SharedToolTip { get; set; } = new();

    public void SetColumn(PipelineColumnDto column, bool isAdmin)
    {
        StageKey = column.StageKey;
        StageName = column.StageName;
        lblHeader.Text = $"{column.StageName} ({column.TotalCount})";
        cards.SuspendLayout();
        cards.Controls.Clear();
        foreach (var card in column.Cards)
        {
            var control = new LeadCardControl();
            control.SetCard(card, isAdmin);
            control.Selected = CardSelected;
            control.MoveRequested = MoveRequested;
            control.DragStarting = DragStarting;
            cards.Controls.Add(control);
        }
        cards.ResumeLayout();
        FitCards();
        lblNotice.Text = column.TotalCount > column.Cards.Count
            ? $"Showing {column.Cards.Count} of {column.TotalCount}. Narrow the filters."
            : "";
        lblNotice.Visible = !string.IsNullOrEmpty(lblNotice.Text);
    }

    private const int MinimumCardWidth = 160;
    private const int CardVerticalGap = 6;
    private bool _fittingCards;

    /// <summary>
    /// Single source of truth for card width. The scrollbar gutter is reserved unconditionally so
    /// the value does not change when a scrollbar appears or disappears; using the outer Width
    /// (rather than ClientSize) keeps a scrollbar from starting a resize loop. Cards get zero
    /// horizontal margin and a capped width, so the value below is exactly what they render at.
    /// </summary>
    private void FitCards()
    {
        if (_fittingCards || cards.IsDisposed) return;
        _fittingCards = true;
        try
        {
            var width = Math.Max(
                MinimumCardWidth, cards.Width - SystemInformation.VerticalScrollBarWidth);
            foreach (var card in cards.Controls.OfType<LeadCardControl>())
                card.SetCardWidth(width, CardVerticalGap);
        }
        finally
        {
            _fittingCards = false;
        }
    }

    public void SetDropState(bool allowed, string? reason)
    {
        BackColor = allowed ? Theme.SuccessTint : Theme.Surface;
        SharedToolTip.SetToolTip(this, allowed ? "" : reason);
        Cursor = allowed ? Cursors.Hand : Cursors.No;
    }

    public void ResetDropState()
    {
        BackColor = Theme.Surface;
        SharedToolTip.SetToolTip(this, "");
        Cursor = Cursors.Default;
    }

    private void ApplyTheme()
    {
        BackColor = Theme.Surface;
        lblHeader.Font = Theme.BodyBold;
        lblHeader.ForeColor = Theme.Navy;
        lblNotice.Font = Theme.Small;
        lblNotice.ForeColor = Theme.Muted;
        cards.BackColor = Theme.Page;
    }
}
