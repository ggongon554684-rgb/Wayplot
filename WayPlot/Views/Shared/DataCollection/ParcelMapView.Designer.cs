using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.UI;
using WayPlot.UI.Controls;
using WayPlot.UI.Maps;

#nullable enable
namespace WayPlot.Views.Shared.DataCollection;

partial class ParcelMapView
{
    private System.ComponentModel.IContainer? components = null;

    private UI.Controls.FlatSplitContainer layoutMain = null!;
    private TableLayoutPanel mapLayout = null!;
    private FlowLayoutPanel mapToolbar = null!;
    private UI.Maps.LeafletMapControl mapControl = null!;
    private Button btnNewParcel = null!;
    private Button btnUndo = null!;
    private Button btnFinish = null!;
    private Button btnCancel = null!;
    private Label lblMapHint = null!;
    private Panel mapErrorBanner = null!;
    private Label lblMapError = null!;
    private UI.Controls.StyledButton btnRetryMap = null!;
    private Label lblMapStatus = null!;
    private System.Windows.Forms.Timer transientStatusTimer = null!;

    private UI.Controls.Card inspector = null!;
    private TableLayoutPanel detailsLayout = null!;
    private UI.Controls.Card headerCard = null!;
    private TableLayoutPanel parcelHeaderLayout = null!;
    private Label lblParcelLabel = null!;
    private Button btnClosePanel = null!;
    private UI.Controls.StatusPill parcelStatus = null!;
    private UI.Controls.DetailSection factsSection = null!;
    private UI.Controls.DetailSection promoSection = null!;
    private UI.Controls.Card descriptionCard = null!;
    private TableLayoutPanel descriptionLayout = null!;
    private Label lblDescription = null!;
    private Label lblLastChanged = null!;

    private UI.Controls.Card actionsCard = null!;
    private TableLayoutPanel actionGroups = null!;
    private TableLayoutPanel parcelActionGroup = null!;
    private Label lblParcelActionsCaption = null!;
    private TableLayoutPanel parcelActions = null!;
    private Button btnEditDetails = null!;
    private Button btnEditShape = null!;
    private Button btnChangePrice = null!;
    private Button btnReassign = null!;
    private Button btnArchive = null!;

    private TableLayoutPanel ownerActionGroup = null!;
    private Label lblOwnerActionsCaption = null!;
    private TableLayoutPanel ownerActions = null!;
    private Button btnEditOwner = null!;
    private Button btnArchiveOwner = null!;

    private UI.Controls.Card photosCard = null!;
    private TableLayoutPanel photoLayout = null!;
    private TableLayoutPanel photoHeaderLayout = null!;
    private Label lblPhotosHeader = null!;
    private Label lblPhotoCount = null!;
    private Label lblPhotoEmpty = null!;
    private FlowLayoutPanel photoActions = null!;
    private Button btnAddPhotos = null!;
    private Button btnRemovePhoto = null!;
    private Button btnDocuments = null!;
    private FlowLayoutPanel flowPhotos = null!;
    private FlowLayoutPanel photoStatusLayout = null!;
    private Label lblPhotoStatus = null!;
    private ProgressBar progressPhotos = null!;

    private UI.Controls.Card leadsCard = null!;
    private TableLayoutPanel leadLayout = null!;
    private TableLayoutPanel leadHeaderLayout = null!;
    private Label lblLeadsHeader = null!;
    private Button btnAttachLead = null!;
    private ListView listLeads = null!;
    private ColumnHeader colContact = null!;
    private ColumnHeader colStage = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            transientStatusTimer?.Stop();
            DisposePhotoResources();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    // Two equal columns; rows are rebuilt in code so hidden role-denied buttons leave no gap.
    private static TableLayoutPanel NewActionGrid() => new()
    {
        AutoSize = true,
        ColumnCount = 2,
        Dock = DockStyle.Top,
        Margin = Padding.Empty,
        RowCount = 0
    };

    private static TableLayoutPanel NewActionGroup(Label captionLabel, TableLayoutPanel grid)
    {
        var panel = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 1,
            Dock = DockStyle.Top,
            Margin = new Padding(0, 0, 0, UI.Theme.SpaceXs),
            RowCount = 2
        };
        return With(panel, captionLabel, grid);
    }

    private static T With<T>(T panel, Label caption, TableLayoutPanel grid) where T : TableLayoutPanel
    {
        caption.AutoSize = true;
        caption.Dock = DockStyle.Top;
        caption.Font = UI.Theme.SmallBold;
        caption.ForeColor = UI.Theme.TextMuted;
        caption.UseMnemonic = false;
        caption.Margin = new Padding(0, 0, 0, UI.Theme.SpaceXs);

        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.Controls.Add(caption, 0, 0);
        panel.Controls.Add(grid, 0, 1);
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        return panel;
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        layoutMain = new UI.Controls.FlatSplitContainer();
        mapLayout = new TableLayoutPanel();
        mapToolbar = new FlowLayoutPanel();
        mapControl = new UI.Maps.LeafletMapControl();
        btnNewParcel = new Button();
        btnUndo = new Button();
        btnFinish = new Button();
        btnCancel = new Button();
        lblMapHint = new Label();
        mapErrorBanner = new Panel();
        lblMapError = new Label();
        btnRetryMap = new UI.Controls.StyledButton();
        lblMapStatus = new Label();
        transientStatusTimer = new System.Windows.Forms.Timer(components);
        inspector = new UI.Controls.Card();
        detailsLayout = new TableLayoutPanel();
        headerCard = new UI.Controls.Card();
        parcelHeaderLayout = new TableLayoutPanel();
        lblParcelLabel = new Label();
        btnClosePanel = new Button();
        parcelStatus = new UI.Controls.StatusPill();
        factsSection = new UI.Controls.DetailSection();
        promoSection = new UI.Controls.DetailSection();
        descriptionCard = new UI.Controls.Card();
        descriptionLayout = new TableLayoutPanel();
        lblDescription = new Label();
        lblLastChanged = new Label();
        actionsCard = new UI.Controls.Card();
        actionGroups = new TableLayoutPanel();
        lblParcelActionsCaption = new Label();
        parcelActions = NewActionGrid();
        parcelActionGroup = NewActionGroup(lblParcelActionsCaption, parcelActions);
        btnEditDetails = new Button();
        btnEditShape = new Button();
        btnChangePrice = new Button();
        btnReassign = new Button();
        btnArchive = new Button();
        lblOwnerActionsCaption = new Label();
        ownerActions = NewActionGrid();
        ownerActionGroup = NewActionGroup(lblOwnerActionsCaption, ownerActions);
        btnEditOwner = new Button();
        btnArchiveOwner = new Button();
        photosCard = new UI.Controls.Card();
        photoLayout = new TableLayoutPanel();
        photoHeaderLayout = new TableLayoutPanel();
        lblPhotosHeader = new Label();
        lblPhotoCount = new Label();
        lblPhotoEmpty = new Label();
        photoActions = new FlowLayoutPanel();
        btnAddPhotos = new Button();
        btnRemovePhoto = new Button();
        btnDocuments = new Button();
        flowPhotos = new FlowLayoutPanel();
        photoStatusLayout = new FlowLayoutPanel();
        lblPhotoStatus = new Label();
        progressPhotos = new ProgressBar();
        leadsCard = new UI.Controls.Card();
        leadLayout = new TableLayoutPanel();
        leadHeaderLayout = new TableLayoutPanel();
        lblLeadsHeader = new Label();
        btnAttachLead = new Button();
        listLeads = new ListView();
        colContact = new ColumnHeader();
        colStage = new ColumnHeader();

        ((System.ComponentModel.ISupportInitialize)layoutMain).BeginInit();
        layoutMain.Panel1.SuspendLayout();
        layoutMain.Panel2.SuspendLayout();
        layoutMain.SuspendLayout();
        mapLayout.SuspendLayout();
        mapToolbar.SuspendLayout();
        mapErrorBanner.SuspendLayout();
        inspector.SuspendLayout();
        detailsLayout.SuspendLayout();
        headerCard.SuspendLayout();
        descriptionCard.SuspendLayout();
        descriptionLayout.SuspendLayout();
        parcelHeaderLayout.SuspendLayout();
        actionsCard.SuspendLayout();
        actionGroups.SuspendLayout();
        parcelActionGroup.SuspendLayout();
        parcelActions.SuspendLayout();
        ownerActionGroup.SuspendLayout();
        ownerActions.SuspendLayout();
        photosCard.SuspendLayout();
        photoLayout.SuspendLayout();
        photoHeaderLayout.SuspendLayout();
        photoActions.SuspendLayout();
        flowPhotos.SuspendLayout();
        photoStatusLayout.SuspendLayout();
        leadsCard.SuspendLayout();
        leadLayout.SuspendLayout();
        leadHeaderLayout.SuspendLayout();
        SuspendLayout();

        // layoutMain — flat 6 px Canvas splitter (no gripper or focus rectangle).
        layoutMain.Dock = DockStyle.Fill;
        layoutMain.Margin = new Padding(0);
        layoutMain.BackColor = UI.Theme.Canvas;
        layoutMain.FixedPanel = FixedPanel.Panel2;
        layoutMain.IsSplitterFixed = false;
        layoutMain.Name = "layoutMain";
        layoutMain.Orientation = Orientation.Vertical;
        layoutMain.SplitterWidth = 6;
        layoutMain.TabIndex = 0;
        layoutMain.Panel1.Controls.Add(mapLayout);

        // mapLayout
        mapLayout.ColumnCount = 1;
        mapLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        mapLayout.Controls.Add(mapToolbar, 0, 0);
        mapLayout.Controls.Add(lblMapHint, 0, 1);
        mapLayout.Controls.Add(mapErrorBanner, 0, 2);
        mapLayout.Controls.Add(mapControl, 0, 3);
        mapLayout.Controls.Add(lblMapStatus, 0, 4);
        mapLayout.BackColor = UI.Theme.Canvas;
        mapLayout.Dock = DockStyle.Fill;
        mapLayout.Margin = new Padding(0);
        mapLayout.Name = "mapLayout";
        mapLayout.RowCount = 5;
        mapLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mapLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mapLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        mapLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        mapLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        // mapToolbar
        mapToolbar.AutoSize = true;
        mapToolbar.BackColor = UI.Theme.Canvas;
        mapToolbar.Controls.Add(btnNewParcel);
        mapToolbar.Controls.Add(btnUndo);
        mapToolbar.Controls.Add(btnFinish);
        mapToolbar.Controls.Add(btnCancel);
        mapToolbar.Dock = DockStyle.Top;
        mapToolbar.Margin = new Padding(UI.Theme.SpaceSm);
        mapToolbar.Name = "mapToolbar";
        mapToolbar.WrapContents = true;
        btnNewParcel.AutoSize = true;
        btnNewParcel.Margin = new Padding(UI.Theme.SpaceXs);
        btnNewParcel.Name = "btnNewParcel";
        btnNewParcel.Text = "New parcel";
        btnUndo.AutoSize = true;
        btnUndo.Margin = new Padding(UI.Theme.SpaceXs);
        btnUndo.Name = "btnUndo";
        btnUndo.Text = "Undo";
        btnFinish.AutoSize = true;
        btnFinish.Margin = new Padding(UI.Theme.SpaceXs);
        btnFinish.Name = "btnFinish";
        btnFinish.Text = "Finish";
        btnCancel.AutoSize = true;
        btnCancel.Margin = new Padding(UI.Theme.SpaceXs);
        btnCancel.Name = "btnCancel";
        btnCancel.Text = "Cancel";

        // lblMapHint
        lblMapHint.AutoSize = true;
        lblMapHint.Dock = DockStyle.Top;
        lblMapHint.ForeColor = UI.Theme.TextMuted;
        lblMapHint.Margin = new Padding(UI.Theme.SpaceMd, 0, UI.Theme.SpaceMd, UI.Theme.SpaceXs);
        lblMapHint.Name = "lblMapHint";
        lblMapHint.Text = "";
        lblMapHint.UseMnemonic = false;
        lblMapHint.Visible = false;

        // mapErrorBanner — a slim sibling above the map, never a full-cover overlay.
        mapErrorBanner.AutoSize = true;
        mapErrorBanner.BackColor = UI.Theme.DangerTint;
        mapErrorBanner.Controls.Add(lblMapError);
        mapErrorBanner.Controls.Add(btnRetryMap);
        mapErrorBanner.Dock = DockStyle.Top;
        mapErrorBanner.Margin = new Padding(UI.Theme.SpaceSm, 0, UI.Theme.SpaceSm, UI.Theme.SpaceXs);
        mapErrorBanner.Name = "mapErrorBanner";
        mapErrorBanner.Padding = new Padding(UI.Theme.SpaceSm);
        mapErrorBanner.Visible = false;
        lblMapError.AutoSize = true;
        lblMapError.Dock = DockStyle.Left;
        lblMapError.ForeColor = UI.Theme.TextPrimary;
        lblMapError.Name = "lblMapError";
        lblMapError.Text = "";
        lblMapError.UseMnemonic = false;
        btnRetryMap.AutoSize = true;
        btnRetryMap.Dock = DockStyle.Right;
        btnRetryMap.Margin = new Padding(UI.Theme.SpaceSm, 0, 0, 0);
        btnRetryMap.Name = "btnRetryMap";
        btnRetryMap.Primary = false;
        btnRetryMap.Text = "Try again";

        // mapControl
        mapControl.Dock = DockStyle.Fill;
        mapControl.Margin = new Padding(0);
        mapControl.Name = "mapControl";
        mapControl.TabIndex = 0;

        // lblMapStatus
        lblMapStatus.AutoSize = true;
        lblMapStatus.Dock = DockStyle.Top;
        lblMapStatus.Margin = new Padding(UI.Theme.SpaceMd, UI.Theme.SpaceXs, UI.Theme.SpaceMd, UI.Theme.SpaceSm);
        lblMapStatus.Name = "lblMapStatus";
        lblMapStatus.Text = "";
        lblMapStatus.UseMnemonic = false;
        lblMapStatus.Visible = false;
        transientStatusTimer.Interval = 4000;

        // inspector — one outer scroll owns the whole pane; no card scrolls inside it.
        inspector.BackColor = UI.Theme.Surface;
        inspector.Content.AutoScroll = true;
        inspector.Content.BackColor = UI.Theme.Canvas;
        inspector.Dock = DockStyle.Fill;
        inspector.Margin = new Padding(0);
        inspector.Name = "inspector";
        inspector.TabIndex = 0;

        // detailsLayout — seven cards with a 12 px section gap; Card supplies the 16 px padding.
        detailsLayout.BackColor = UI.Theme.Canvas;
        detailsLayout.AutoSize = true;
        detailsLayout.ColumnCount = 1;
        detailsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        detailsLayout.Controls.Add(headerCard, 0, 0);
        detailsLayout.Controls.Add(factsSection, 0, 1);
        detailsLayout.Controls.Add(descriptionCard, 0, 2);
        detailsLayout.Controls.Add(actionsCard, 0, 3);
        detailsLayout.Controls.Add(photosCard, 0, 4);
        detailsLayout.Controls.Add(leadsCard, 0, 5);
        detailsLayout.Controls.Add(promoSection, 0, 6);
        detailsLayout.Dock = DockStyle.Top;
        detailsLayout.Margin = Padding.Empty;
        detailsLayout.Name = "detailsLayout";
        detailsLayout.RowCount = 7;
        for (var row = 0; row < detailsLayout.RowCount; row++)
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        detailsLayout.TabIndex = 0;

        // header card
        headerCard.AutoSize = true;
        headerCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        headerCard.Content.AutoSize = true;
        headerCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        headerCard.Dock = DockStyle.Top;
        headerCard.Margin = new Padding(0, 0, 0, UI.Theme.SpaceMd);
        headerCard.Name = "headerCard";
        parcelHeaderLayout.AutoSize = true;
        parcelHeaderLayout.ColumnCount = 3;
        parcelHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        parcelHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        parcelHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        parcelHeaderLayout.Controls.Add(lblParcelLabel, 0, 0);
        parcelHeaderLayout.Controls.Add(parcelStatus, 1, 0);
        parcelHeaderLayout.Controls.Add(btnClosePanel, 2, 0);
        parcelHeaderLayout.Dock = DockStyle.Top;
        parcelHeaderLayout.Name = "parcelHeaderLayout";
        parcelHeaderLayout.RowCount = 1;
        parcelHeaderLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lblParcelLabel.AutoEllipsis = true;
        lblParcelLabel.AutoSize = true;
        lblParcelLabel.Dock = DockStyle.Fill;
        lblParcelLabel.Font = UI.Theme.Heading;
        lblParcelLabel.ForeColor = UI.Theme.TextPrimary;
        lblParcelLabel.Name = "lblParcelLabel";
        lblParcelLabel.Text = "Parcel";
        lblParcelLabel.UseMnemonic = false;
        // A docked pill stretches to the full row height; anchor it instead so the shared
        // 22 logical px pill height is preserved at every DPI.
        parcelStatus.Dock = DockStyle.None;
        parcelStatus.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        parcelStatus.Margin = new Padding(0, 0, UI.Theme.SpaceSm, 0);
        parcelStatus.Name = "parcelStatus";
        parcelStatus.SetStatus("ParcelStatus", "Available", "Available");
        btnClosePanel.AutoSize = true;
        btnClosePanel.Dock = DockStyle.Right;
        btnClosePanel.Name = "btnClosePanel";
        btnClosePanel.Text = "Close";
        headerCard.Content.Controls.Add(parcelHeaderLayout);

        // factsSection — code adds the same 13 existing fact rows in a compact two-column grid.
        factsSection.AutoSize = true;
        factsSection.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        factsSection.Content.AutoSize = true;
        factsSection.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        factsSection.Content.AutoScroll = false;
        factsSection.Content.Dock = DockStyle.Top;
        factsSection.Dock = DockStyle.Top;
        factsSection.Heading = "Facts";
        factsSection.Margin = new Padding(0, 0, 0, UI.Theme.SpaceMd);
        factsSection.Name = "factsSection";

        // description card — muted body text with the last-changed line as a small caption.
        descriptionCard.AutoSize = true;
        descriptionCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        descriptionCard.Content.AutoSize = true;
        descriptionCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        descriptionCard.Dock = DockStyle.Top;
        descriptionCard.Margin = new Padding(0, 0, 0, UI.Theme.SpaceMd);
        descriptionCard.Name = "descriptionCard";
        descriptionLayout.AutoSize = true;
        descriptionLayout.ColumnCount = 1;
        descriptionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        descriptionLayout.Controls.Add(lblDescription, 0, 0);
        descriptionLayout.Controls.Add(lblLastChanged, 0, 1);
        descriptionLayout.Dock = DockStyle.Top;
        descriptionLayout.Name = "descriptionLayout";
        descriptionLayout.RowCount = 2;
        descriptionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        descriptionLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lblDescription.AutoSize = true;
        lblDescription.Dock = DockStyle.Top;
        lblDescription.Font = UI.Theme.Body;
        lblDescription.ForeColor = UI.Theme.TextMuted;
        lblDescription.Name = "lblDescription";
        lblDescription.Text = "";
        lblDescription.UseMnemonic = false;
        lblLastChanged.AutoSize = true;
        lblLastChanged.Dock = DockStyle.Top;
        lblLastChanged.Font = UI.Theme.Small;
        lblLastChanged.ForeColor = UI.Theme.TextMuted;
        lblLastChanged.Name = "lblLastChanged";
        lblLastChanged.Text = "";
        lblLastChanged.UseMnemonic = false;
        descriptionCard.Content.Controls.Add(descriptionLayout);

        // actions card — captions and rows are rebuilt in code from visible buttons only.
        actionsCard.AutoSize = true;
        actionsCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        actionsCard.Content.AutoSize = true;
        actionsCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        actionsCard.Dock = DockStyle.Top;
        actionsCard.Margin = new Padding(0, 0, 0, UI.Theme.SpaceMd);
        actionsCard.Name = "actionsCard";
        actionGroups.AutoSize = true;
        actionGroups.ColumnCount = 1;
        actionGroups.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        actionGroups.Controls.Add(parcelActionGroup, 0, 0);
        actionGroups.Controls.Add(ownerActionGroup, 0, 1);
        actionGroups.Dock = DockStyle.Top;
        actionGroups.Name = "actionGroups";
        actionGroups.RowCount = 2;
        actionGroups.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        actionGroups.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        actionsCard.Content.Controls.Add(actionGroups);

        // parcel actions
        lblParcelActionsCaption.Text = "Parcel";
        parcelActions.Controls.Add(btnEditDetails);
        parcelActions.Controls.Add(btnEditShape);
        parcelActions.Controls.Add(btnChangePrice);
        parcelActions.Controls.Add(btnReassign);
        parcelActions.Controls.Add(btnArchive);
        btnEditDetails.AutoSize = true;
        btnEditDetails.Name = "btnEditDetails";
        btnEditDetails.Text = "Edit details";
        btnEditShape.AutoSize = true;
        btnEditShape.Name = "btnEditShape";
        btnEditShape.Text = "Edit shape";
        btnChangePrice.AutoSize = true;
        btnChangePrice.Name = "btnChangePrice";
        btnChangePrice.Text = "Change price";
        btnReassign.AutoSize = true;
        btnReassign.Name = "btnReassign";
        btnReassign.Text = "Reassign";
        btnArchive.AutoSize = true;
        btnArchive.Name = "btnArchive";
        btnArchive.Text = "Archive";

        // owner actions
        lblOwnerActionsCaption.Text = "Owner";
        ownerActions.Controls.Add(btnEditOwner);
        ownerActions.Controls.Add(btnArchiveOwner);
        btnEditOwner.AutoSize = true;
        btnEditOwner.Name = "btnEditOwner";
        btnEditOwner.Text = "Edit owner";
        btnArchiveOwner.AutoSize = true;
        btnArchiveOwner.Name = "btnArchiveOwner";
        btnArchiveOwner.Text = "Archive owner";

        // photos card
        photosCard.AutoSize = true;
        photosCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        photosCard.Content.AutoSize = true;
        photosCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        photosCard.Dock = DockStyle.Top;
        photosCard.Margin = new Padding(0, 0, 0, UI.Theme.SpaceMd);
        photosCard.Name = "photosCard";
        photoLayout.AutoSize = true;
        photoLayout.ColumnCount = 1;
        photoLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        photoLayout.Controls.Add(photoHeaderLayout, 0, 0);
        photoLayout.Controls.Add(flowPhotos, 0, 1);
        photoLayout.Controls.Add(lblPhotoEmpty, 0, 1);
        photoLayout.Controls.Add(photoStatusLayout, 0, 2);
        photoLayout.Dock = DockStyle.Top;
        photoLayout.Name = "photoLayout";
        photoLayout.RowCount = 3;
        for (var row = 0; row < photoLayout.RowCount; row++)
            photoLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        photoHeaderLayout.AutoSize = true;
        photoHeaderLayout.ColumnCount = 3;
        photoHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        photoHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        photoHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        photoHeaderLayout.Controls.Add(lblPhotosHeader, 0, 0);
        photoHeaderLayout.Controls.Add(lblPhotoCount, 1, 0);
        photoHeaderLayout.Controls.Add(photoActions, 2, 0);
        photoHeaderLayout.Dock = DockStyle.Top;
        photoHeaderLayout.Name = "photoHeaderLayout";
        photoHeaderLayout.RowCount = 1;
        photoHeaderLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lblPhotosHeader.AutoSize = true;
        lblPhotosHeader.Dock = DockStyle.Left;
        lblPhotosHeader.Font = UI.Theme.BodyBold;
        lblPhotosHeader.ForeColor = UI.Theme.TextPrimary;
        lblPhotosHeader.Name = "lblPhotosHeader";
        lblPhotosHeader.Text = "Photos";
        lblPhotosHeader.UseMnemonic = false;
        lblPhotoCount.AutoSize = true;
        lblPhotoCount.Dock = DockStyle.Left;
        lblPhotoCount.Font = UI.Theme.Small;
        lblPhotoCount.ForeColor = UI.Theme.TextMuted;
        lblPhotoCount.Margin = new Padding(UI.Theme.SpaceSm, 0, 0, 0);
        lblPhotoCount.Name = "lblPhotoCount";
        lblPhotoCount.Text = "0 photos";
        lblPhotoCount.UseMnemonic = false;
        photoActions.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        photoActions.AutoSize = true;
        photoActions.FlowDirection = FlowDirection.LeftToRight;
        photoActions.Margin = Padding.Empty;
        photoActions.Name = "photoActions";
        photoActions.WrapContents = true;
        // Add then Documents then Remove: Danger stays last in the wrapping action row.
        photoActions.Controls.Add(btnAddPhotos);
        photoActions.Controls.Add(btnDocuments);
        photoActions.Controls.Add(btnRemovePhoto);
        btnAddPhotos.AutoSize = true;
        btnAddPhotos.Name = "btnAddPhotos";
        btnAddPhotos.Text = "Add photos...";
        btnDocuments.AutoSize = true;
        btnDocuments.Name = "btnDocuments";
        btnDocuments.Text = "Documents...";
        btnRemovePhoto.AutoSize = true;
        btnRemovePhoto.Name = "btnRemovePhoto";
        btnRemovePhoto.Text = "Remove";

        var thumbGap = UI.Maps.ParcelMapPresentation.PhotoStripGapLogical / 2;
        flowPhotos.AutoSize = true;
        flowPhotos.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        flowPhotos.Dock = DockStyle.Top;
        flowPhotos.FlowDirection = FlowDirection.LeftToRight;
        flowPhotos.Margin = new Padding(thumbGap);
        flowPhotos.Name = "flowPhotos";
        flowPhotos.WrapContents = true;
        lblPhotoEmpty.AutoSize = true;
        lblPhotoEmpty.Dock = DockStyle.Top;
        lblPhotoEmpty.Font = UI.Theme.Small;
        lblPhotoEmpty.ForeColor = UI.Theme.TextMuted;
        lblPhotoEmpty.Margin = new Padding(0, 0, 0, UI.Maps.ParcelMapPresentation.PhotoStripGapLogical);
        lblPhotoEmpty.Name = "lblPhotoEmpty";
        lblPhotoEmpty.Text = "No photos yet";
        lblPhotoEmpty.UseMnemonic = false;

        photoStatusLayout.AutoSize = true;
        photoStatusLayout.Controls.Add(lblPhotoStatus);
        photoStatusLayout.Controls.Add(progressPhotos);
        photoStatusLayout.Dock = DockStyle.Top;
        photoStatusLayout.Name = "photoStatusLayout";
        photoStatusLayout.WrapContents = true;
        photoStatusLayout.Visible = false;
        lblPhotoStatus.AutoSize = true;
        lblPhotoStatus.Name = "lblPhotoStatus";
        lblPhotoStatus.Text = "Select a parcel to view photos.";
        lblPhotoStatus.UseMnemonic = false;
        progressPhotos.MarqueeAnimationSpeed = 30;
        progressPhotos.Name = "progressPhotos";
        progressPhotos.Style = ProgressBarStyle.Marquee;
        progressPhotos.Visible = false;
        photosCard.Content.Controls.Add(photoLayout);

        // leads card
        leadsCard.AutoSize = true;
        leadsCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        leadsCard.Content.AutoSize = true;
        leadsCard.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        leadsCard.Dock = DockStyle.Top;
        leadsCard.Margin = new Padding(0, 0, 0, UI.Theme.SpaceMd);
        leadsCard.Name = "leadsCard";
        leadLayout.AutoSize = true;
        leadLayout.ColumnCount = 1;
        leadLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        leadLayout.Controls.Add(leadHeaderLayout, 0, 0);
        leadLayout.Controls.Add(listLeads, 0, 1);
        leadLayout.Dock = DockStyle.Top;
        leadLayout.Name = "leadLayout";
        leadLayout.RowCount = 2;
        leadLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leadLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leadHeaderLayout.AutoSize = true;
        leadHeaderLayout.ColumnCount = 2;
        leadHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        leadHeaderLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        leadHeaderLayout.Controls.Add(lblLeadsHeader, 0, 0);
        leadHeaderLayout.Controls.Add(btnAttachLead, 1, 0);
        leadHeaderLayout.Dock = DockStyle.Top;
        leadHeaderLayout.Name = "leadHeaderLayout";
        leadHeaderLayout.RowCount = 1;
        leadHeaderLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lblLeadsHeader.AutoSize = true;
        lblLeadsHeader.Dock = DockStyle.Fill;
        lblLeadsHeader.Font = UI.Theme.BodyBold;
        lblLeadsHeader.ForeColor = UI.Theme.TextPrimary;
        lblLeadsHeader.Name = "lblLeadsHeader";
        lblLeadsHeader.Text = "Leads";
        lblLeadsHeader.UseMnemonic = false;
        btnAttachLead.AutoSize = true;
        btnAttachLead.Name = "btnAttachLead";
        btnAttachLead.Text = "Attach lead";
        listLeads.BorderStyle = BorderStyle.None;
        listLeads.Columns.AddRange(new[] { colContact, colStage });
        listLeads.Dock = DockStyle.Top;
        listLeads.FullRowSelect = true;
        listLeads.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        listLeads.Height = 0;
        listLeads.HideSelection = false;
        listLeads.MultiSelect = false;
        listLeads.Name = "listLeads";
        listLeads.OwnerDraw = true;
        listLeads.TabIndex = 5;
        listLeads.UseCompatibleStateImageBehavior = false;
        listLeads.View = View.Details;
        colContact.Text = "Contact";
        colContact.Width = LogicalToDeviceUnits(210);
        colStage.Text = "Stage";
        colStage.Width = LogicalToDeviceUnits(100);
        leadsCard.Content.Controls.Add(leadLayout);

        // promo section — the campaigns whose offer or audience names this lot, filled in code.
        promoSection.AutoSize = true;
        promoSection.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        promoSection.Content.AutoSize = true;
        promoSection.Content.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        promoSection.Dock = DockStyle.Top;
        promoSection.Heading = "Promos and campaigns";
        promoSection.Margin = new Padding(0, 0, 0, UI.Theme.SpaceMd);
        promoSection.Name = "promoSection";

        inspector.Content.Controls.Add(detailsLayout);
        layoutMain.Panel2.Controls.Add(inspector);

        // ParcelMapView
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Controls.Add(layoutMain);
        Name = "ParcelMapView";
        Size = new Size(1104, 504);

        layoutMain.Panel1.ResumeLayout(false);
        layoutMain.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)layoutMain).EndInit();
        layoutMain.ResumeLayout(false);
        mapLayout.ResumeLayout(false);
        mapLayout.PerformLayout();
        mapToolbar.ResumeLayout(false);
        mapToolbar.PerformLayout();
        mapErrorBanner.ResumeLayout(false);
        mapErrorBanner.PerformLayout();
        inspector.ResumeLayout(false);
        detailsLayout.ResumeLayout(false);
        detailsLayout.PerformLayout();
        headerCard.ResumeLayout(false);
        descriptionCard.ResumeLayout(false);
        descriptionLayout.ResumeLayout(false);
        descriptionLayout.PerformLayout();
        parcelHeaderLayout.ResumeLayout(false);
        parcelHeaderLayout.PerformLayout();
        actionsCard.ResumeLayout(false);
        actionGroups.ResumeLayout(false);
        parcelActionGroup.ResumeLayout(false);
        parcelActions.ResumeLayout(false);
        parcelActions.PerformLayout();
        ownerActionGroup.ResumeLayout(false);
        ownerActions.ResumeLayout(false);
        ownerActions.PerformLayout();
        photosCard.ResumeLayout(false);
        photoLayout.ResumeLayout(false);
        photoLayout.PerformLayout();
        photoHeaderLayout.ResumeLayout(false);
        photoHeaderLayout.PerformLayout();
        photoActions.ResumeLayout(false);
        photoActions.PerformLayout();
        flowPhotos.ResumeLayout(false);
        photoStatusLayout.ResumeLayout(false);
        photoStatusLayout.PerformLayout();
        leadsCard.ResumeLayout(false);
        leadLayout.ResumeLayout(false);
        leadLayout.PerformLayout();
        leadHeaderLayout.ResumeLayout(false);
        leadHeaderLayout.PerformLayout();
        ResumeLayout(false);
    }
}
