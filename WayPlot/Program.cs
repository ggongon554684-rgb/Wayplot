using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Services.Staff.Actions;
using WayPlot.domain.Services.Staff.Campaigns;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.domain.Services.SuperAdmin.Platform;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Admin.DataCollection;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.UI;
using WayPlot.Api.Actions;
using WayPlot.Api.Admin;
using WayPlot.Api.Auth;
using WayPlot.Api.Branching;
using WayPlot.Api.BusinessIntelligence;
using WayPlot.Api.Campaigns;
using WayPlot.Api.DataCollection;
using WayPlot.Api.DealsPayments;
using WayPlot.Api.MainTransaction;
using WayPlot.Api.Platform;
using WayPlot.domain.Common.Diagnostics;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.Presenters.Shell;
using WayPlot.Shell;
using WayPlot.UI.Infrastructure;
using WayPlot.UI.Maps;
using WayPlot.Views.Auth;
using WayPlot.Views.Shared.Common;
using WayPlot.Views.Shell;

namespace WayPlot;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        // A dialog or menu that fails must not take the whole program down. Without a handler
        // Windows terminates the process on the first unhandled exceptions.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ReportUnexpected(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppLog.Error(
            "Unhandled exception", e.ExceptionObject as Exception ?? new InvalidOperationException("Unknown"));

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
        builder.Services.AddSingleton<RegistrationClient>();
        // Run SA1: the Admin Panel always calls WayPlot.api. The desktop never receives or holds
        // a Master connection string, so there is no direct-database mode and no Api:Use* flag.
        builder.Services.AddSingleton<ApiPlatformAdminService>();
        builder.Services.AddSingleton<IPlatformAdminService>(
            sp => sp.GetRequiredService<ApiPlatformAdminService>());

        // Everything the desktop app needs to reach the tenant database. No Master connection string.
        builder.Services.AddWayPlotTenantClient(serverName);

        // The parcel screen can talk to WayPlot.api instead of the tenant database directly. Both
        // implementations are registered, so flipping Api:UseParcelApi is the only change needed.
        // Default false: the app behaves exactly as before.
        var useParcelApi = bool.TryParse(builder.Configuration["Api:UseParcelApi"], out var parcelApi)
            && parcelApi;
        builder.Services.AddSingleton<ApiParcelService>();
        builder.Services.AddSingleton<IParcelService>(sp => useParcelApi
            ? sp.GetRequiredService<ApiParcelService>()
            : sp.GetRequiredService<ParcelService>());
        builder.Services.AddSingleton<IParcelAdminService>(sp => useParcelApi
            ? sp.GetRequiredService<ApiParcelService>()
            : sp.GetRequiredService<ParcelAdminService>());

        // The contacts screen has its own switch. Both implementations are registered, so flipping
        // Api:UseContactsApi is the only change needed; it is independent of the parcel switch.
        var useContactsApi = bool.TryParse(builder.Configuration["Api:UseContactsApi"], out var contactsApi)
            && contactsApi;
        builder.Services.AddSingleton<ApiContactService>();
        builder.Services.AddSingleton<IContactService>(sp => useContactsApi
            ? sp.GetRequiredService<ApiContactService>()
            : sp.GetRequiredService<ContactService>());

        // Phase 2a switches: Leads, Pipeline config & scoring rules, Interactions, and ServiceCases.
        var useLeadsApi = bool.TryParse(builder.Configuration["Api:UseLeadsApi"], out var leadsApi)
            && leadsApi;
        builder.Services.AddSingleton<ApiLeadService>();
        builder.Services.AddSingleton<ILeadService>(sp => useLeadsApi
            ? sp.GetRequiredService<ApiLeadService>()
            : sp.GetRequiredService<LeadService>());

        var usePipelineApi = bool.TryParse(builder.Configuration["Api:UsePipelineApi"], out var pipelineApi)
            && pipelineApi;
        builder.Services.AddSingleton<ApiPipelineConfigService>();
        builder.Services.AddSingleton<IPipelineConfigService>(sp => usePipelineApi
            ? sp.GetRequiredService<ApiPipelineConfigService>()
            : sp.GetRequiredService<PipelineConfigService>());
        builder.Services.AddSingleton<ApiLeadScoringRulesService>();
        builder.Services.AddSingleton<ILeadScoringRulesService>(sp => usePipelineApi
            ? sp.GetRequiredService<ApiLeadScoringRulesService>()
            : sp.GetRequiredService<LeadScoringRulesService>());

        var useInteractionsApi = bool.TryParse(builder.Configuration["Api:UseInteractionsApi"], out var interactionsApi)
            && interactionsApi;
        builder.Services.AddSingleton<ApiInteractionService>();
        builder.Services.AddSingleton<IInteractionService>(sp => useInteractionsApi
            ? sp.GetRequiredService<ApiInteractionService>()
            : sp.GetRequiredService<InteractionService>());

        var useServiceCasesApi = bool.TryParse(builder.Configuration["Api:UseServiceCasesApi"], out var serviceCasesApi)
            && serviceCasesApi;
        builder.Services.AddSingleton<ApiServiceCaseService>();
        builder.Services.AddSingleton<IServiceCaseService>(sp => useServiceCasesApi
            ? sp.GetRequiredService<ApiServiceCaseService>()
            : sp.GetRequiredService<ServiceCaseService>());

        // Phase 2b switches: Deals/payments, Commissions, Landowner payouts, and Documents.
        var useDealsApi = bool.TryParse(builder.Configuration["Api:UseDealsApi"], out var dealsApi)
            && dealsApi;
        builder.Services.AddSingleton<ApiDealService>();
        builder.Services.AddSingleton<IDealService>(sp => useDealsApi
            ? sp.GetRequiredService<ApiDealService>()
            : sp.GetRequiredService<DealService>());

        var useCommissionsApi = bool.TryParse(builder.Configuration["Api:UseCommissionsApi"], out var commissionsApi)
            && commissionsApi;
        builder.Services.AddSingleton<ApiCommissionService>();
        builder.Services.AddSingleton<ICommissionService>(sp => useCommissionsApi
            ? sp.GetRequiredService<ApiCommissionService>()
            : sp.GetRequiredService<CommissionService>());

        var usePayoutsApi = bool.TryParse(builder.Configuration["Api:UsePayoutsApi"], out var payoutsApi)
            && payoutsApi;
        builder.Services.AddSingleton<ApiLandownerPayoutService>();
        builder.Services.AddSingleton<ILandownerPayoutService>(sp => usePayoutsApi
            ? sp.GetRequiredService<ApiLandownerPayoutService>()
            : sp.GetRequiredService<LandownerPayoutService>());

        var useDocumentsApi = bool.TryParse(builder.Configuration["Api:UseDocumentsApi"], out var documentsApi)
            && documentsApi;
        builder.Services.AddSingleton<ApiDocumentService>();
        builder.Services.AddSingleton<IDocumentService>(sp => useDocumentsApi
            ? sp.GetRequiredService<ApiDocumentService>()
            : sp.GetRequiredService<DocumentService>());

        // Phase 2c switches: Team/staff & branches, and Company profile.
        var useStaffApi = bool.TryParse(builder.Configuration["Api:UseStaffApi"], out var staffApi)
            && staffApi;
        builder.Services.AddSingleton<ApiStaffService>();
        builder.Services.AddSingleton<IStaffService>(sp => useStaffApi
            ? sp.GetRequiredService<ApiStaffService>()
            : sp.GetRequiredService<StaffService>());

        var useCompanyProfileApi = bool.TryParse(
            builder.Configuration["Api:UseCompanyProfileApi"], out var companyProfileApi)
            && companyProfileApi;
        builder.Services.AddSingleton<ApiCompanyProfileService>();
        builder.Services.AddSingleton<ICompanyProfileService>(sp => useCompanyProfileApi
            ? sp.GetRequiredService<ApiCompanyProfileService>()
            : sp.GetRequiredService<CompanyProfileService>());

        // Phase 2d switches: Business Intelligence, Actions (inbox/rules/reminders), and Campaigns.
        var useBusinessIntelligenceApi = bool.TryParse(
            builder.Configuration["Api:UseBusinessIntelligenceApi"], out var biApi)
            && biApi;
        builder.Services.AddSingleton<ApiBusinessIntelligenceService>();
        builder.Services.AddSingleton<IBusinessIntelligenceService>(sp => useBusinessIntelligenceApi
            ? sp.GetRequiredService<ApiBusinessIntelligenceService>()
            : sp.GetRequiredService<BusinessIntelligenceService>());

        var useActionsApi = bool.TryParse(builder.Configuration["Api:UseActionsApi"], out var actionsApi)
            && actionsApi;
        builder.Services.AddSingleton<ApiActionInboxService>();
        builder.Services.AddSingleton<IActionInboxService>(sp => useActionsApi
            ? sp.GetRequiredService<ApiActionInboxService>()
            : sp.GetRequiredService<ActionInboxService>());
        builder.Services.AddSingleton<ApiActionRulesService>();
        builder.Services.AddSingleton<IActionRulesService>(sp => useActionsApi
            ? sp.GetRequiredService<ApiActionRulesService>()
            : sp.GetRequiredService<ActionRulesService>());
        builder.Services.AddSingleton<ApiMessageService>();
        builder.Services.AddSingleton<IMessageService>(sp => useActionsApi
            ? sp.GetRequiredService<ApiMessageService>()
            : sp.GetRequiredService<MessageService>());

        var useCampaignsApi = bool.TryParse(builder.Configuration["Api:UseCampaignsApi"], out var campaignsApi)
            && campaignsApi;
        builder.Services.AddSingleton<ApiCampaignService>();
        builder.Services.AddSingleton<ICampaignService>(sp => useCampaignsApi
            ? sp.GetRequiredService<ApiCampaignService>()
            : sp.GetRequiredService<CampaignService>());

        // Phase 2e switch: Parcel photos.
        var useParcelPhotosApi = bool.TryParse(
            builder.Configuration["Api:UseParcelPhotosApi"], out var parcelPhotosApi)
            && parcelPhotosApi;
        builder.Services.AddSingleton<ApiParcelPhotoService>();
        builder.Services.AddSingleton<IParcelPhotoService>(sp => useParcelPhotosApi
            ? sp.GetRequiredService<ApiParcelPhotoService>()
            : sp.GetRequiredService<ParcelPhotoService>());

        // Tier C Branching switch: Branches & per-branch commission splits.
        var useBranchesApi = bool.TryParse(
            builder.Configuration["Api:UseBranchesApi"], out var branchesApi)
            && branchesApi;
        builder.Services.AddSingleton<ApiBranchService>();
        builder.Services.AddSingleton<IBranchService>(sp => useBranchesApi
            ? sp.GetRequiredService<ApiBranchService>()
            : sp.GetRequiredService<BranchService>());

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
            var isSuperAdmin = login.Role == Roles.SuperAdmin;
            var shell = new MainShell(
                presenter,
                views,
                isSuperAdmin ? null : sp.GetRequiredService<IActionInboxService>());

            // The name in the top bar opens the account; the company profile it links to is the
            // workspace's letterhead, editable by a Tenant Admin and readable by everyone else.
            // Super Admin has no tenant workspace, so no company profile is loaded or shown.
            var canEditProfile = login.Role == Roles.TenantAdmin;
            shell.AccountRequested = () =>
            {
                using var dialog = new AccountDialog(login, canEditProfile, showCompanyProfile: !isSuperAdmin);
                dialog.ChangePasswordHandler = request =>
                    sp.GetRequiredService<AuthClient>().ChangePasswordAsync(request);
                if (!isSuperAdmin)
                {
                    var companyProfile = sp.GetRequiredService<ICompanyProfileService>();
                    dialog.LoadProfile = companyProfile.GetAsync;
                    dialog.SaveProfile = companyProfile.SaveAsync;
                }
                dialog.ShowDialog(shell);
            };
            return shell;
        });

        builder.Services.AddTransient<LoginForm>();
        builder.Services.AddTransient<DocumentsDialog>();

        using var host = builder.Build();
        Application.Run(host.Services.GetRequiredService<LoginForm>());
    }

    /// <summary>
    /// Logs an exception that escaped a screen or dialog and tells the user, so a single faulty
    /// action does not silently close the whole program.
    /// </summary>
    private static void ReportUnexpected(Exception exception)
    {
        AppLog.Error("Unhandled UI thread exception", exception);
        MessageBox.Show(
            "The screen hit an unexpected problem. Nothing was changed; the details were written to the log.",
            "WayPlot CRM",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}
