#nullable enable
using WayPlot.UI;
using WayPlot.UI.Controls;

namespace WayPlot.Views.Shared.DataCollection;

partial class PhotoViewerDialog
{
    private System.ComponentModel.IContainer? components = null;
    private PictureBox picturePhoto = null!;
    private Label lblFileName = null!;
    private Label lblStatus = null!;
    private ProgressBar progressPhoto = null!;
    private StyledButton btnPrevious = null!;
    private StyledButton btnNext = null!;
    private StyledButton btnClose = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeViewerImage();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }
}
