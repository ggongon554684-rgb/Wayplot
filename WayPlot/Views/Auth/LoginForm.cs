using WayPlot.domain.Common;
using WayPlot.infrastructure.Data.Seed;
using WayPlot.infrastructure.Tenancy;
using WayPlot.UI;
using WayPlot.domain.Services.Staff.MainTransaction;
using Microsoft.Extensions.Logging;
using WayPlot.Api.Auth;
using WayPlot.Api.Platform;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.UI.Controls;
using WayPlot.UI.Dialogs;
using WayPlot.UI.Forms;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Layout;
using WayPlot.Views.Public.Registration;
using WayPlot.Views.Shell;

namespace WayPlot.Views.Auth;

/// <summary>
/// Sign-in screen on DialogBase: a navy brand panel beside a white card of FieldRows. Behavior is
/// unchanged; only the presentation moved to the shared tokens (M8).
/// </summary>
public partial class LoginForm : DialogBase
{
    private readonly AuthClient _auth;
    private readonly SessionStarter _sessionStarter;
    private readonly TenantSeeder _seeder;
    private readonly Func<LoginResult, MainShell> _shellFactory;
    private readonly IDealService _dealService;
    private readonly ILogger<LoginForm> _logger;
    private readonly RegistrationClient? _registrationClient;

    public LoginForm(AuthClient auth, SessionStarter sessionStarter, TenantSeeder seeder,
        Func<LoginResult, MainShell> shellFactory, IDealService dealService, ILogger<LoginForm> logger,
        RegistrationClient? registrationClient = null)
    {
        _auth = auth;
        _sessionStarter = sessionStarter;
        _seeder = seeder;
        _shellFactory = shellFactory;
        _dealService = dealService;
        _logger = logger;
        _registrationClient = registrationClient;

        Text = "WayPlot CRM";
        Heading = "Sign in";
        StartPosition = FormStartPosition.CenterScreen;

        var navy = new Panel
        {
            Name = "brandPanel",
            Dock = DockStyle.Left,
            Width = LogicalToDeviceUnits(170),
            BackColor = Theme.Navy,
            Padding = new Padding(LogicalToDeviceUnits(Theme.SpaceLg))
        };
        lblTitle = new Label
        {
            Dock = DockStyle.Fill,
            Text = "WayPlot CRM",
            Font = Theme.Title,
            ForeColor = Theme.OnDark,
            TextAlign = ContentAlignment.MiddleLeft,
            UseMnemonic = false
        };
        navy.Controls.Add(lblTitle);

        txtUser = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Username", Font = Theme.Body };
        txtPass = new TextBox
        {
            Dock = DockStyle.Fill,
            PlaceholderText = "Password",
            UseSystemPasswordChar = true,
            Font = Theme.Body
        };
        lblMessage = new Label
        {
            AutoSize = true,
            MaximumSize = new Size(LogicalToDeviceUnits(320), 0),
            ForeColor = Theme.TextMuted,
            Font = Theme.Small,
            UseMnemonic = false
        };

        var userRow = new FieldRow(txtUser) { LabelText = "Username", Required = true };
        var passRow = new FieldRow(txtPass) { LabelText = "Password", Required = true };
        var section = new FormSection("Credentials");
        section.AddRows([userRow, passRow]);

        var card = new Card { Name = "loginCard", Dock = DockStyle.Fill };
        var cardBody = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Theme.Surface
        };
        cardBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        cardBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cardBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cardBody.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        lnkRegister = new LinkLabel
        {
            Name = "lnkRegister",
            AutoSize = true,
            Text = "Register your business",
            Font = Theme.Body,
            ForeColor = Theme.Primary,
            LinkColor = Theme.Primary,
            ActiveLinkColor = Theme.PrimaryDark,
            UseMnemonic = false,
            Margin = new Padding(0, LogicalToDeviceUnits(Theme.SpaceSm), 0, 0)
        };
        lnkRegister.LinkClicked += (_, _) => OpenRegistration();
        cardBody.Controls.Add(section, 0, 0);
        cardBody.Controls.Add(lblMessage, 0, 1);
        cardBody.Controls.Add(lnkRegister, 0, 2);
        card.Content.Controls.Add(cardBody);

        // The Fill card is added first so the Left brand panel docks first and claims its
        // own strip; otherwise the card covers the brand panel and hides the FieldRow captions.
        ContentPanel.Controls.Add(card);
        ContentPanel.Controls.Add(navy);

        btnSignIn = AddFooterButton("Sign in", true, DialogResult.None);
        btnSignIn.Click += btnSignIn_Click;
        AcceptButton = btnSignIn;
        FitToContent();
        GrowUntilCardBodyFits(card, cardBody);
        ApplyTheme();
    }

    /// <summary>
    /// The credentials card docks Fill beside the brand panel, so it reports no preferred height and
    /// FitToContent sizes the dialog from the content host alone. The register link then sits under
    /// the footer. Measure the card body and grow the dialog by the shortfall, so the link is on
    /// screen at the default size and at 125 percent DPI.
    /// </summary>
    private void GrowUntilCardBodyFits(Card card, Control cardBody)
    {
        ContentPanel.PerformLayout();
        if (cardBody.Width <= 0) return;

        var bodyHeight = cardBody.GetPreferredSize(new Size(cardBody.Width, 0)).Height;
        var required = LoginCardLayout.RequiredHeight(
            card.Content.Top + cardBody.Top, bodyHeight, card.Padding.Bottom);
        var available = ContentPanel.ClientSize.Height - ContentPanel.Padding.Vertical;
        var shortfall = LoginCardLayout.Shortfall(required, available);
        if (shortfall <= 0) return;

        ClientSize = new Size(ClientSize.Width, LoginCardLayout.GrownHeight(ClientSize.Height, shortfall));
    }

    /// <summary>Colors and fonts come from the shared Theme class, so they change in one place.</summary>
    private void ApplyTheme()
    {
        lblTitle.Font = Theme.Title;
        lblTitle.ForeColor = Theme.OnDark;
        lblMessage.ForeColor = Theme.TextMuted;
    }

    private async void btnSignIn_Click(object? sender, EventArgs e)
    {
        try
        {
            btnSignIn.Enabled = false;
            var login = await _auth.LoginAsync(txtUser.Text.Trim(), txtPass.Text);
            if (login is null)
            {
                lblMessage.Text = "Invalid username or password.";
                return;
            }

            var started = await _sessionStarter.StartAsync(login);
            if (!started.Ok)
            {
                lblMessage.Text = started.Message;
                return;
            }

            if (login.Role != Roles.SuperAdmin)
            {
                lblMessage.Text = "Preparing your workspace...";
                // Only the seeded demo tenants carry demo data. A workspace created by registration
                // approval starts empty, so the seeder is not called there and no seed error appears.
                if (_seeder.ShouldSeed)
                {
                    var seeded = await _seeder.SeedAsync(login.TenantName);
                    if (!seeded.Ok)
                        MessageBox.Show(this, seeded.Message, "WayPlot CRM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                _ = Task.Run(async () =>
                {
                    try { await _dealService.RefreshDealStatusesAsync(); }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Could not refresh deal statuses after sign-in for tenant {TenantId}.", login.TenantId);
                    }
                });
            }

            txtPass.Clear();
            OpenShell(login);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            AppLog.Error("LoginForm.btnSignIn_Click", ex);
            if (!IsDisposed)
                lblMessage.Text = "Cannot reach the server. Try again.";
        }
        catch (Exception ex)
        {
            AppLog.Error("LoginForm.btnSignIn_Click", ex);
            if (!IsDisposed)
                lblMessage.Text = "Could not start the session. Try again.";
        }
        finally
        {
            if (!IsDisposed)
                btnSignIn.Enabled = true;
        }
    }

    private void OpenRegistration()
    {
        using var dialog = new RegisterBusinessDialog(_registrationClient);
        dialog.ShowDialog(this);
    }

    private void OpenShell(LoginResult login)
    {
        var shell = _shellFactory(login);
        shell.SignOutRequested += (_, _) =>
        {
            _auth.ClearToken();
            _sessionStarter.End();
        };
        shell.FormClosed += (_, _) =>
        {
            if (!shell.IsSigningOut)
            {
                Close();
                return;
            }

            txtUser.Clear();
            txtPass.Clear();
            lblMessage.Text = string.Empty;
            Show();
            Activate();
        };
        Hide();
        shell.Show();
    }
}
