using System.ComponentModel;
using WayPlot.UI.Controls;

namespace WayPlot.UI.Layout;

/// <summary>The four states a data screen can be in. Loading is never a final state.</summary>
public enum ViewState
{
    Loading,
    Content,
    Empty,
    Error
}

/// <summary>
/// Generic state host: a docked content area plus a centred message for Loading, Empty and
/// Error. Screens give it strings and a content control; it knows nothing about domain data.
/// Callers guarantee a final state by using try/catch/finally around their load.
/// </summary>
public sealed class StateOverlay : UserControl
{
    private readonly Panel _contentHost = new() { Dock = DockStyle.Fill, BackColor = Theme.Surface };
    private readonly Panel _statePanel = new() { Dock = DockStyle.Fill, BackColor = Theme.Background };
    private readonly TableLayoutPanel _centre = new()
    {
        AutoSize = true,
        ColumnCount = 1,
        RowCount = 4,
        BackColor = Theme.Background
    };
    private readonly Label _title = new()
    {
        AutoSize = true,
        Font = Theme.Heading,
        ForeColor = Theme.TextPrimary,
        TextAlign = ContentAlignment.MiddleCenter
    };
    private readonly Label _detail = new()
    {
        AutoSize = true,
        Font = Theme.Body,
        ForeColor = Theme.TextMuted,
        TextAlign = ContentAlignment.MiddleCenter
    };
    private readonly ProgressBar _progress = new()
    {
        Style = ProgressBarStyle.Marquee,
        MarqueeAnimationSpeed = 30,
        Dock = DockStyle.Top
    };
    private readonly StyledButton _action = new() { Primary = true, Visible = false };

    private Control? _content;
    private ViewState _state = ViewState.Content;
    private string _message = string.Empty;
    private string? _actionText;
    private Action? _actionCallback;

    public StateOverlay()
    {
        Dock = DockStyle.Fill;   // Never collapse to the UserControl 150x150 default in a layout cell.
        BackColor = Theme.Background;
        _detail.MaximumSize = new Size(LogicalToDeviceUnits(360), 0);
        _progress.Width = LogicalToDeviceUnits(180);
        _progress.Height = LogicalToDeviceUnits(8);
        _progress.Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceMd), 0, 0);

        _centre.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _centre.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _centre.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _centre.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _centre.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _centre.Controls.Add(_title, 0, 0);
        _centre.Controls.Add(_detail, 0, 1);
        _centre.Controls.Add(_progress, 0, 2);
        _centre.Controls.Add(_action, 0, 3);
        _action.Click += (_, _) => _actionCallback?.Invoke();

        _statePanel.Controls.Add(_centre);
        Controls.Add(_contentHost);
        Controls.Add(_statePanel);
        ApplyState();
    }

    /// <summary>The control shown in the Content state. Ownership stays with the caller.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Control? ContentControl
    {
        get => _content;
        set
        {
            if (ReferenceEquals(_content, value)) return;
            if (_content is not null) _contentHost.Controls.Remove(_content);
            _content = value;
            if (_content is not null)
            {
                _content.Dock = DockStyle.Fill;
                _contentHost.Controls.Add(_content);
            }
        }
    }

    [DefaultValue(ViewState.Content)]
    public ViewState State
    {
        get => _state;
        set
        {
            if (_state == value) return;
            _state = value;
            ApplyState();
        }
    }

    /// <summary>Context for the current non-content state (for example an error message).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public string Message
    {
        get => _message;
        set
        {
            _message = value ?? string.Empty;
            if (_state != ViewState.Content) ApplyState();
        }
    }

    public void SetLoading(string? message = null)
    {
        _message = message ?? string.Empty;
        _state = ViewState.Loading;
        ApplyState();
    }

    public void SetContent() => State = ViewState.Content;

    public void SetEmpty(string? message = null)
    {
        _message = message ?? string.Empty;
        _state = ViewState.Empty;
        ApplyState();
    }

    public void SetError(string? message = null)
    {
        _message = message ?? string.Empty;
        _state = ViewState.Error;
        ApplyState();
    }

    /// <summary>Gives Empty and Error states a single action button with a callback.</summary>
    public void SetAction(string text, Action callback)
    {
        _actionText = text;
        _actionCallback = callback;
        _action.Text = text ?? string.Empty;
        ApplyState();
    }

    public void ClearAction()
    {
        _actionText = null;
        _actionCallback = null;
        ApplyState();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        CentreMessage();
    }

    private void ApplyState()
    {
        var showContent = _state == ViewState.Content;
        _contentHost.Visible = showContent;
        _statePanel.Visible = !showContent;
        _progress.Visible = _state == ViewState.Loading;
        _action.Visible = _state is ViewState.Empty or ViewState.Error
                          && _actionCallback is not null
                          && !string.IsNullOrWhiteSpace(_actionText);

        switch (_state)
        {
            case ViewState.Loading:
                _title.Text = string.IsNullOrWhiteSpace(_message) ? "Loading" : _message;
                _detail.Text = "Please wait.";
                _title.ForeColor = Theme.TextPrimary;
                break;
            case ViewState.Empty:
                _title.Text = string.IsNullOrWhiteSpace(_message) ? "Nothing to show" : _message;
                _detail.Text = string.Empty;
                _title.ForeColor = Theme.TextMuted;
                break;
            case ViewState.Error:
                _title.Text = "Could not load this screen";
                _detail.Text = string.IsNullOrWhiteSpace(_message) ? "Try again." : _message;
                _title.ForeColor = Theme.Danger;
                break;
        }

        CentreMessage();
    }

    private void CentreMessage()
    {
        if (_centre.Width >= Width || _centre.Height >= Height) return;
        _centre.Location = new Point((Width - _centre.Width) / 2, (Height - _centre.Height) / 2);
    }
}
