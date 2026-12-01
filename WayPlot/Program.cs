using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WayPlot.domain.Common;
using WayPlot.domain.Contracts;
using WayPlot.domain.Interfaces;
using WayPlot.infrastructure;
using WayPlot.Presenters;
using WayPlot.Views;
using WayPlot.domain.Services.Actions;
using WayPlot.domain.Services.DataCollection;
using WayPlot.domain.Services.MainTransaction;
using WayPlot.domain.Services.Admin;
using WayPlot.UI;

namespace WayPlot;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        AppScreenExtensions.RegisterExtensions();
        TimingLog.Info = AppLog.Info;
        try
        {
            DocumentTempFiles.Cleanup();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            MessageBox.Show(
                "Some temporary document files could not be cleared.",
                "WayPlot CRM",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory
        });
        var apiUrl = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5039";
        var serverName = builder.Configuration["Tenancy:ServerName"] ?? "(localdb)\\MSSQLLocalDB";
        builder.Services.AddSingleton<Func<bool>>(_ => () => builder.Environment.IsDevelopment());
        var mapTileOptions = new MapTileOptions(
            builder.Configuration["MapTiles:TileUrlTemplate"] ?? MapTileOptions.Default.TileUrlTemplate,
            builder.Configuration["MapTiles:Attribution"] ?? MapTileOptions.Default.Attribution);

        builder.Services.AddSingleton(new HttpClient { BaseAddress = new Uri(apiUrl) });
        builder.Services.AddSingleton<AuthClient>();

        // Everything the desktop app needs to reach the tenant database. No Master connection string.
        builder.Services.AddWayPlotTenantClient(serverName);

        // The shell is built after login, from the signed-in user's LoginResult.
        builder.Services.AddSingleton<Func<LoginResult, MainShell>>(sp => login =>
        {
            var modules = AppModules.Build(sp, mapTileOptions);
            var presenter = new MainShellPresenter(
                login,
                sp.GetRequiredService<ICurrentUser>(),
                modules,
                sp.GetRequiredService<ITenantFeatures>());
            var views = modules.ToDictionary(module => module.Key, module => module.Factory);
            var shell = new MainShell(presenter, views, sp.GetRequiredService<ActionInboxService>());

            // The name in the top bar opens the account; the company profile it links to is the
            // workspace's letterhead, editable by a Tenant Admin and readable by everyone else.
            var companyProfile = sp.GetRequiredService<CompanyProfileService>();
            var canEditProfile = login.Role == Roles.TenantAdmin;
            shell.AccountRequested = () =>
            {
                using var dialog = new AccountDialog(login, canEditProfile)
                {
                    LoadProfile = companyProfile.GetAsync,
                    SaveProfile = companyProfile.SaveAsync
                };
                dialog.ShowDialog(shell);
            };
            return shell;
        });

        builder.Services.AddTransient<LoginForm>();
        builder.Services.AddTransient<DocumentsDialog>();

        using var host = builder.Build();
        Application.Run(host.Services.GetRequiredService<LoginForm>());
    }
}
