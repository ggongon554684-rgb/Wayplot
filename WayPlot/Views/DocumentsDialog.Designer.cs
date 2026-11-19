#nullable disable
namespace WayPlot.Views
{
    partial class DocumentsDialog
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                components?.Dispose();
                _toolTip?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            layout = new TableLayoutPanel();
            lblTitle = new Label();
            typeLayout = new FlowLayoutPanel();
            lblType = new Label();
            cboType = new ComboBox();
            listDocuments = new ListView();
            colType = new ColumnHeader();
            colFileName = new ColumnHeader();
            colSize = new ColumnHeader();
            colUploader = new ColumnHeader();
            colUploaded = new ColumnHeader();
            lblStatus = new Label();
            toolbar = new FlowLayoutPanel();
            btnAdd = new Button();
            btnOpen = new Button();
            btnSaveAs = new Button();
            btnRemove = new Button();
            btnClose = new Button();
            layout.SuspendLayout();
            typeLayout.SuspendLayout();
            toolbar.SuspendLayout();
            SuspendLayout();
            //
            // layout
            //
            layout.ColumnCount = 1;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.Controls.Add(lblTitle, 0, 0);
            layout.Controls.Add(typeLayout, 0, 1);
            layout.Controls.Add(listDocuments, 0, 2);
            layout.Controls.Add(lblStatus, 0, 3);
            layout.Controls.Add(toolbar, 0, 4);
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(18);
            layout.RowCount = 5;
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Name = "layout";
            //
            // lblTitle
            //
            lblTitle.AutoSize = true;
            lblTitle.Margin = new Padding(0, 0, 0, 10);
            lblTitle.Name = "lblTitle";
            lblTitle.Text = "Documents";
            //
            // typeLayout
            //
            typeLayout.AutoSize = true;
            typeLayout.Controls.Add(lblType);
            typeLayout.Controls.Add(cboType);
            typeLayout.Dock = DockStyle.Fill;
            typeLayout.Margin = new Padding(0, 0, 0, 8);
            typeLayout.Name = "typeLayout";
            typeLayout.WrapContents = false;
            //
            // lblType
            //
            lblType.AutoSize = true;
            lblType.Margin = new Padding(0, 6, 8, 0);
            lblType.Name = "lblType";
            lblType.Text = "Document type";
            //
            // cboType
            //
            cboType.DropDownStyle = ComboBoxStyle.DropDownList;
            cboType.FormattingEnabled = true;
            cboType.Margin = new Padding(0);
            cboType.Name = "cboType";
            cboType.Size = new Size(190, 28);
            cboType.TabIndex = 0;
            //
            // listDocuments
            //
            listDocuments.Columns.AddRange(new ColumnHeader[] { colType, colFileName, colSize, colUploader, colUploaded });
            listDocuments.Dock = DockStyle.Fill;
            listDocuments.FullRowSelect = true;
            listDocuments.HideSelection = false;
            listDocuments.MultiSelect = false;
            listDocuments.Name = "listDocuments";
            listDocuments.TabIndex = 1;
            listDocuments.UseCompatibleStateImageBehavior = false;
            listDocuments.View = View.Details;
            //
            // columns
            //
            colType.Text = "Type";
            colFileName.Text = "File name";
            colSize.Text = "Size";
            colUploader.Text = "Uploaded by";
            colUploaded.Text = "Uploaded";
            //
            // lblStatus
            //
            lblStatus.AutoSize = true;
            lblStatus.Margin = new Padding(0, 8, 0, 6);
            lblStatus.Name = "lblStatus";
            lblStatus.Text = "Loading documents...";
            lblStatus.UseMnemonic = false;
            //
            // toolbar
            //
            toolbar.AutoSize = true;
            toolbar.Controls.Add(btnAdd);
            toolbar.Controls.Add(btnOpen);
            toolbar.Controls.Add(btnSaveAs);
            toolbar.Controls.Add(btnRemove);
            toolbar.Controls.Add(btnClose);
            toolbar.Dock = DockStyle.Right;
            toolbar.FlowDirection = FlowDirection.RightToLeft;
            toolbar.Margin = new Padding(0);
            toolbar.Name = "toolbar";
            toolbar.WrapContents = false;
            //
            // buttons
            //
            ConfigureButton(btnClose, "btnClose", "Close", 4);
            ConfigureButton(btnRemove, "btnRemove", "Remove", 3);
            ConfigureButton(btnSaveAs, "btnSaveAs", "Save as...", 2);
            ConfigureButton(btnOpen, "btnOpen", "Open", 1);
            ConfigureButton(btnAdd, "btnAdd", "Add...", 0);
            //
            // DocumentsDialog
            //
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(920, 520);
            Controls.Add(layout);
            MinimizeBox = false;
            MinimumSize = new Size(700, 400);
            Name = "DocumentsDialog";
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Text = "Documents";
            layout.ResumeLayout(false);
            layout.PerformLayout();
            typeLayout.ResumeLayout(false);
            typeLayout.PerformLayout();
            toolbar.ResumeLayout(false);
            toolbar.PerformLayout();
            ResumeLayout(false);
        }

        private static void ConfigureButton(Button button, string name, string text, int tabIndex)
        {
            button.AutoSize = true;
            button.Margin = new Padding(8, 0, 0, 0);
            button.Name = name;
            button.Text = text;
            button.TabIndex = tabIndex;
            button.UseVisualStyleBackColor = false;
        }

        private TableLayoutPanel layout;
        private Label lblTitle;
        private FlowLayoutPanel typeLayout;
        private Label lblType;
        private ComboBox cboType;
        private ListView listDocuments;
        private ColumnHeader colType;
        private ColumnHeader colFileName;
        private ColumnHeader colSize;
        private ColumnHeader colUploader;
        private ColumnHeader colUploaded;
        private Label lblStatus;
        private FlowLayoutPanel toolbar;
        private Button btnAdd;
        private Button btnOpen;
        private Button btnSaveAs;
        private Button btnRemove;
        private Button btnClose;
    }
}
