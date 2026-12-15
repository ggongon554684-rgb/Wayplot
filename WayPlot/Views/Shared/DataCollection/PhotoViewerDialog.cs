using WayPlot.domain.Common;
using WayPlot.UI;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Entities;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;

namespace WayPlot.Views.Shared.DataCollection;

public partial class PhotoViewerDialog : DialogBase
{
    private readonly IReadOnlyList<ParcelPhotoThumbnailDto> _photos;
    private readonly Func<Guid, Task<ServiceResult<ParcelPhotoImageDto>>> _loadImage;
    private int _index;
    private bool _loading;

    public PhotoViewerDialog(
        IReadOnlyList<ParcelPhotoThumbnailDto> photos,
        int initialIndex,
        Func<Guid, Task<ServiceResult<ParcelPhotoImageDto>>> loadImage)
    {
        _photos = photos;
        _index = initialIndex;
        _loadImage = loadImage;
        Heading = "Parcel photo";
        Text = "Parcel photo";

        lblFileName = new Label
        {
            AutoEllipsis = true,
            Dock = DockStyle.Fill,
            Font = Theme.BodyBold,
            ForeColor = Theme.TextPrimary,
            Text = "Photo",
            UseMnemonic = false
        };
        picturePhoto = new PictureBox
        {
            Dock = DockStyle.Fill,
            BackColor = Theme.Surface,
            SizeMode = PictureBoxSizeMode.Zoom,
            MinimumSize = new Size(0, LogicalToDeviceUnits(420))
        };
        lblStatus = new Label
        {
            AutoSize = true,
            Dock = DockStyle.Fill,
            Font = Theme.Body,
            ForeColor = Theme.TextMuted,
            Text = string.Empty,
            UseMnemonic = false
        };
        progressPhoto = new ProgressBar
        {
            Dock = DockStyle.Fill,
            MarqueeAnimationSpeed = 30,
            Style = ProgressBarStyle.Marquee,
            MinimumSize = new Size(0, LogicalToDeviceUnits(Theme.ControlHeight / 2)),
            Visible = false
        };

        var section = new FormSection("Photo viewer");
        section.AddRows([
            new FieldRow(lblFileName) { LabelText = string.Empty },
            new FieldRow(picturePhoto) { LabelText = "Image" },
            new FieldRow(lblStatus) { LabelText = string.Empty },
            new FieldRow(progressPhoto) { LabelText = string.Empty }
        ]);
        AddSection(section);

        btnPrevious = AddFooterButton("Previous", false, DialogResult.None);
        btnNext = AddFooterButton("Next", false, DialogResult.None);
        btnClose = AddFooterButton("Close", true, DialogResult.Cancel);
        CancelButton = btnClose;

        btnPrevious.Click += (_, _) => AsyncUiEvent.Run(this, async () =>
        {
            if (_index > 0)
            {
                _index--;
                await LoadCurrentPhotoAsync();
            }
        }, "Could not load the photo. Try again.");
        btnNext.Click += (_, _) => AsyncUiEvent.Run(this, async () =>
        {
            if (_index < _photos.Count - 1)
            {
                _index++;
                await LoadCurrentPhotoAsync();
            }
        }, "Could not load the photo. Try again.");
        btnClose.Click += (_, _) => Close();
        Shown += (_, _) => AsyncUiEvent.Run(this, LoadCurrentPhotoAsync, "Could not load the photo. Try again.");
        FitToContent();
    }

    private async Task LoadCurrentPhotoAsync()
    {
        if (_photos.Count == 0 || _loading || IsDisposed)
            return;

        _loading = true;
        lblFileName.Text = $"{_photos[_index].FileName} ({_index + 1} of {_photos.Count})";
        lblStatus.Text = "Loading photo...";
        progressPhoto.Visible = true;
        UpdateNavigation();
        try
        {
            var result = await _loadImage(_photos[_index].Id);
            if (IsDisposed)
                return;
            if (!result.Ok || result.Value is null)
            {
                lblStatus.Text = result.Message;
                return;
            }

            using var stream = new MemoryStream(result.Value.ImageBytes);
            using var decoded = Image.FromStream(stream);
            var next = new Bitmap(decoded);
            var previous = picturePhoto.Image;
            picturePhoto.Image = next;
            previous?.Dispose();
            lblStatus.Text = string.Empty;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                lblStatus.Text = $"Could not load photo. {ex.Message}";
        }
        finally
        {
            _loading = false;
            if (!IsDisposed)
            {
                progressPhoto.Visible = false;
                UpdateNavigation();
            }
        }
    }

    private void UpdateNavigation()
    {
        btnPrevious.Enabled = !_loading && _index > 0;
        btnNext.Enabled = !_loading && _index < _photos.Count - 1;
    }

    private void DisposeViewerImage()
    {
        picturePhoto.Image?.Dispose();
        picturePhoto.Image = null;
    }
}
