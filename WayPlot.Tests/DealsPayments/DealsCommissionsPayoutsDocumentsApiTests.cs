using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using WayPlot.domain.Common;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.infrastructure;
using WayPlot.infrastructure.Tenancy;
using Xunit;
using WayPlot.Api.Auth;
using WayPlot.api.Controllers.Admin.DealsPayments;
using WayPlot.api.Controllers.Staff.DealsPayments;
using WayPlot.Api.DealsPayments;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Admin.DealsPayments;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Entities;
using WayPlot.domain.Services.Admin.DealsPayments;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.Tests.DealsPayments;

/// <summary>
/// Phase 2b contracts: JWT role refusal on Deals, Commissions, LandownerPayouts and Documents
/// controllers, route/body ID guards, API client routes and enum-as-text / binary round-trips,
/// and request-scoped API DI.
/// </summary>
public sealed class DealsCommissionsPayoutsDocumentsApiTests
{
    private const string MasterConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_Master;Trusted_Connection=True;TrustServerCertificate=True";

    private const string TenantConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=WayPlot_TenantA;Trusted_Connection=True";

    // ---- Controller role refusal tests ---------------------------------------------------------

    [Theory]
    // DealsController
    [InlineData(typeof(DealsController), nameof(DealsController.ListAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListAsync), Roles.BranchManager, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListAsync), Roles.Agent, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.GetAdminReviewQueueAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.GetAdminReviewQueueAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.GetAdminReviewQueueAsync), Roles.Agent, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.GetAdminReviewQueueAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.RefreshDealStatusesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.RefreshDealStatusesAsync), Roles.BranchManager, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.RefreshDealStatusesAsync), Roles.Agent, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.RefreshDealStatusesAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListCandidatesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListCandidatesAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListCandidatesAsync), Roles.Agent, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListCandidatesAsync), Roles.TenantAdmin, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.RequestClosedAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.RequestClosedAsync), Roles.Agent, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ConfirmClosedAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ConfirmClosedAsync), Roles.Agent, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ConfirmClosedAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ReturnRequestAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ReturnRequestAsync), Roles.Agent, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ReturnRequestAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.CancelDealAsync), Roles.Agent, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.CancelDealAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.CancelDealAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.DefaultDealAsync), Roles.Agent, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.DefaultDealAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListPaymentsAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ListPaymentsAsync), Roles.BranchManager, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.RecordPaymentAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.RecordPaymentAsync), Roles.Agent, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.RecordPaymentAsync), Roles.TenantAdmin, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ConfirmPaymentAsync), Roles.Agent, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ConfirmPaymentAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ConfirmPaymentAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(DealsController), nameof(DealsController.ReturnPaymentAsync), Roles.Agent, false)]
    [InlineData(typeof(DealsController), nameof(DealsController.ReturnPaymentAsync), Roles.TenantAdmin, true)]
    // CommissionsController
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.ListAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.ListAsync), Roles.BranchManager, true)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.ListAsync), Roles.Agent, true)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.ListAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.GetRulesAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.GetRulesAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.GetRulesAsync), Roles.Agent, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.GetRulesAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.SaveRulesAsync), Roles.Agent, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.SaveRulesAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.SaveRulesAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.ApproveAsync), Roles.Agent, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.ApproveAsync), Roles.BranchManager, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.ApproveAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.MarkPaidAsync), Roles.Agent, false)]
    [InlineData(typeof(CommissionsController), nameof(CommissionsController.MarkPaidAsync), Roles.TenantAdmin, true)]
    // LandownerPayoutsController (Admin only)
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.ListPayoutsForDealAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.ListPayoutsForDealAsync), Roles.BranchManager, false)]
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.ListPayoutsForDealAsync), Roles.Agent, false)]
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.ListPayoutsForDealAsync), Roles.TenantAdmin, true)]
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.RecordPayoutAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.RecordPayoutAsync), Roles.BranchManager, false)]
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.RecordPayoutAsync), Roles.Agent, false)]
    [InlineData(typeof(LandownerPayoutsController), nameof(LandownerPayoutsController.RecordPayoutAsync), Roles.TenantAdmin, true)]
    // DocumentsController
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.ListForDealAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.ListForDealAsync), Roles.BranchManager, true)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.ListForDealAsync), Roles.Agent, true)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.ListForParcelAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.ListForParcelAsync), Roles.BranchManager, true)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.OpenAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.OpenAsync), Roles.BranchManager, true)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.AddForDealAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.AddForDealAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.AddForDealAsync), Roles.Agent, true)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.AddForDealAsync), Roles.TenantAdmin, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.AddForParcelAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.AddForParcelAsync), Roles.Agent, true)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.RemoveAsync), Roles.SuperAdmin, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.RemoveAsync), Roles.BranchManager, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.RemoveAsync), Roles.Agent, false)]
    [InlineData(typeof(DocumentsController), nameof(DocumentsController.RemoveAsync), Roles.TenantAdmin, true)]
    public async Task Controllers_enforce_jwt_roles_and_refuse_wrong_roles(
        Type controllerType, string actionName, string role, bool expectedAllowed)
    {
        var method = controllerType.GetMethod(actionName, BindingFlags.Public | BindingFlags.Instance);
        Assert.NotNull(method);

        var authorizeAttributes = controllerType.GetCustomAttributes<AuthorizeAttribute>(inherit: true)
            .Concat(method!.GetCustomAttributes<AuthorizeAttribute>(inherit: true))
            .ToArray();
        Assert.NotEmpty(authorizeAttributes);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        await using var provider = services.BuildServiceProvider();
        var authService = provider.GetRequiredService<IAuthorizationService>();
        var policyProvider = provider.GetRequiredService<IAuthorizationPolicyProvider>();
        var policy = await AuthorizationPolicy.CombineAsync(policyProvider, authorizeAttributes);
        Assert.NotNull(policy);

        var principal = Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.B, role, "user.test");
        var result = await authService.AuthorizeAsync(principal, null, policy!);

        Assert.Equal(expectedAllowed, result.Succeeded);
    }

    // ---- Route/body ID mismatch guards ---------------------------------------------------------

    [Fact]
    public async Task Controllers_refuse_mismatched_route_and_body_ids()
    {
        var dealsController = new DealsController(new ThrowingDealService());
        var paymentMismatch = await dealsController.RecordPaymentAsync(
            Guid.NewGuid(),
            new RecordPaymentRequest(Guid.NewGuid(), 1000m, DateTime.UtcNow, PaymentMethod.Cash, "OR-001"));
        Assert.False(paymentMismatch.Ok);
        Assert.Equal("The deal in the address does not match the deal in the request.", paymentMismatch.Message);

        var payoutsController = new LandownerPayoutsController(new ThrowingLandownerPayoutService());
        var payoutMismatch = await payoutsController.RecordPayoutAsync(
            Guid.NewGuid(),
            new RecordLandownerPayoutRequest(Guid.NewGuid(), 5000m, DateTime.Today, "REF-1"));
        Assert.False(payoutMismatch.Ok);
        Assert.Equal("The deal in the address does not match the deal in the request.", payoutMismatch.Message);

        var docsController = new DocumentsController(new ThrowingDocumentService());
        var dealDocMismatch = await docsController.AddForDealAsync(
            Guid.NewGuid(),
            new AddDealDocumentRequest(Guid.NewGuid(), DocumentType.Contract, "contract.pdf", [0x25, 0x50, 0x44, 0x46, 0x2D]));
        Assert.False(dealDocMismatch.Ok);
        Assert.Equal("The deal in the address does not match the deal in the request.", dealDocMismatch.Message);

        var parcelDocMismatch = await docsController.AddForParcelAsync(
            Guid.NewGuid(),
            new AddParcelDocumentRequest(Guid.NewGuid(), DocumentType.Title, "title.pdf", [0x25, 0x50, 0x44, 0x46, 0x2D]));
        Assert.False(parcelDocMismatch.Ok);
        Assert.Equal("The parcel in the address does not match the parcel in the request.", parcelDocMismatch.Message);
    }

    // ---- API client contract tests -------------------------------------------------------------

    [Fact]
    public async Task ApiDealService_serializes_enums_as_text_and_maps_routes()
    {
        var dealId = Guid.NewGuid();
        var expected = new DealListItem(
            dealId, Guid.NewGuid(), "Ana Cruz", "Lot 1", LeadStage.Closed, false,
            500000m, 0m, 50000m, 10000m, 0m, 450000m, DealStatus.Current, true, true,
            DateTime.UtcNow, ParcelStatus.Sold, false, false);

        var confirmSent = new CapturedRequest();
        var confirmClient = new ApiDealService(
            HttpReturning(ServiceResult<DealListItem>.Success(expected, "Confirmed."), confirmSent),
            EmptyAuth());
        var confirmed = await confirmClient.ConfirmClosedAsync(dealId, ParcelStatus.Sold);
        Assert.True(confirmed.Ok);
        Assert.Equal(HttpMethod.Post, confirmSent.Method);
        Assert.Equal($"/api/v1/deals/{dealId}/confirm-closed", confirmSent.Path);
        Assert.Contains("\"Sold\"", confirmSent.Body);

        var cancelSent = new CapturedRequest();
        var cancelClient = new ApiDealService(
            HttpReturning(ServiceResult<DealListItem>.Success(expected, "Cancelled."), cancelSent),
            EmptyAuth());
        await cancelClient.CancelDealAsync(dealId, "Buyer backed out", DealMoneyOutcome.PartlyRefunded, 10000m);
        Assert.Equal(HttpMethod.Post, cancelSent.Method);
        Assert.Equal($"/api/v1/deals/{dealId}/cancel", cancelSent.Path);
        Assert.Contains("\"PartlyRefunded\"", cancelSent.Body);

        var paymentSent = new CapturedRequest();
        var paymentItem = new PaymentListItem(
            Guid.NewGuid(), dealId, DateTime.UtcNow, 25000m, PaymentMethod.BankTransfer,
            "OR-2026-01", PaymentStatus.AwaitingAdmin, null);
        var paymentClient = new ApiDealService(
            HttpReturning(ServiceResult<PaymentListItem>.Success(paymentItem, "Recorded."), paymentSent),
            EmptyAuth());
        var recorded = await paymentClient.RecordPaymentAsync(new RecordPaymentRequest(
            dealId, 25000m, DateTime.UtcNow, PaymentMethod.BankTransfer, "OR-2026-01"));
        Assert.True(recorded.Ok);
        Assert.Equal(PaymentMethod.BankTransfer, recorded.Value!.Method);
        Assert.Equal($"/api/v1/deals/{dealId}/payments", paymentSent.Path);
        Assert.Contains("\"BankTransfer\"", paymentSent.Body);
    }

    [Fact]
    public async Task ApiCommissionService_and_ApiLandownerPayoutService_map_routes_and_enums()
    {
        var payoutId = Guid.NewGuid();
        var approveSent = new CapturedRequest();
        var commissionClient = new ApiCommissionService(
            HttpReturning(ServiceResult<bool>.Success(true, "Payout approved."), approveSent),
            EmptyAuth());
        var approved = await commissionClient.ApproveAsync(PayoutKind.ReferralBonus, payoutId);
        Assert.True(approved.Ok);
        Assert.Equal(HttpMethod.Post, approveSent.Method);
        Assert.Equal($"/api/v1/commissions/ReferralBonus/{payoutId}/approve", approveSent.Path);

        var saveRulesSent = new CapturedRequest();
        var rulesSnapshot = new CommissionRulesSnapshot(null, []);
        var rulesClient = new ApiCommissionService(
            HttpReturning(ServiceResult<CommissionRulesSnapshot>.Success(rulesSnapshot, "Saved."), saveRulesSent),
            EmptyAuth());
        await rulesClient.SaveRulesAsync(new CommissionRulesRequest(
            CommissionCalculationType.Percent, 5m, 50m, 50m, 0m,
            CommissionCalculationType.Fixed, 100m, CommissionPayableTiming.AfterDownPayment, 1));
        Assert.Equal(HttpMethod.Put, saveRulesSent.Method);
        Assert.Equal("/api/v1/commissions/rules", saveRulesSent.Path);
        Assert.Contains("\"AfterDownPayment\"", saveRulesSent.Body);

        var dealId = Guid.NewGuid();
        var landownerSent = new CapturedRequest();
        var landownerItem = new LandownerPayoutListItem(
            Guid.NewGuid(), "Juan Dela Cruz", 15000m, DateTime.Now, "CV-100", "admin.b");
        var landownerClient = new ApiLandownerPayoutService(
            HttpReturning(ServiceResult<LandownerPayoutListItem>.Success(landownerItem, "Recorded."), landownerSent),
            EmptyAuth());
        var payout = await landownerClient.RecordPayoutAsync(
            new RecordLandownerPayoutRequest(dealId, 15000m, DateTime.Today, "CV-100"));
        Assert.True(payout.Ok);
        Assert.Equal(HttpMethod.Post, landownerSent.Method);
        Assert.Equal($"/api/v1/landowner-payouts/deals/{dealId}", landownerSent.Path);
    }

    [Fact]
    public async Task ApiDocumentService_round_trips_binary_bytes_and_maps_routes()
    {
        var dealId = Guid.NewGuid();
        var docId = Guid.NewGuid();
        byte[] pdfBytes = [0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34];

        var addSent = new CapturedRequest();
        var docItem = new DocumentListItem(docId, DocumentType.Contract, "contract.pdf", pdfBytes.Length, "admin.b", DateTime.Now);
        var addClient = new ApiDocumentService(
            HttpReturning(ServiceResult<DocumentListItem>.Success(docItem, "Document added."), addSent),
            EmptyAuth());
        var added = await addClient.AddForDealAsync(new AddDealDocumentRequest(dealId, DocumentType.Contract, "contract.pdf", pdfBytes));
        Assert.True(added.Ok);
        Assert.Equal(HttpMethod.Post, addSent.Method);
        Assert.Equal($"/api/v1/documents/deals/{dealId}", addSent.Path);
        Assert.Contains("\"Contract\"", addSent.Body);
        Assert.Contains(Convert.ToBase64String(pdfBytes), addSent.Body);

        var openSent = new CapturedRequest();
        var openClient = new ApiDocumentService(
            HttpReturning(ServiceResult<DocumentContent>.Success(new DocumentContent("contract.pdf", "application/pdf", pdfBytes)), openSent),
            EmptyAuth());
        var opened = await openClient.OpenAsync(docId);
        Assert.True(opened.Ok);
        Assert.Equal(HttpMethod.Get, openSent.Method);
        Assert.Equal($"/api/v1/documents/{docId}/content", openSent.Path);
        Assert.Equal(pdfBytes, opened.Value!.Bytes);

        var removeClient = new ApiDocumentService(
            new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))))
            {
                BaseAddress = new Uri("http://127.0.0.1:5039/")
            },
            EmptyAuth());
        var forbidden = await removeClient.RemoveAsync(docId);
        Assert.False(forbidden.Ok);
        Assert.Equal("You do not have permission to do that.", forbidden.Message);
    }

    [Fact]
    public async Task Scoped_api_graph_resolves_all_phase_2b_services_per_request()
    {
        var services = new ServiceCollection();
        services.AddWayPlotInfrastructure(MasterConnectionString);
        services.AddWayPlotTenantApi();
        await using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true });

        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ApiCurrentUser>()
            .Apply(TenantRequestIdentity.FromClaims(
                Principal(Guid.NewGuid(), Guid.NewGuid(), Tier.B, Roles.TenantAdmin, "admin.b"),
                branchId: null,
                readOnly: false));
        scope.ServiceProvider.GetRequiredService<TenantRequestState>().Start(TenantConnectionString);

        Assert.IsType<DealService>(scope.ServiceProvider.GetRequiredService<IDealService>());
        Assert.IsType<CommissionService>(scope.ServiceProvider.GetRequiredService<ICommissionService>());
        Assert.IsType<LandownerPayoutService>(scope.ServiceProvider.GetRequiredService<ILandownerPayoutService>());
        Assert.IsType<DocumentService>(scope.ServiceProvider.GetRequiredService<IDocumentService>());
    }

    // ---- Helpers -------------------------------------------------------------------------------

    private static HttpClient HttpReturning<T>(ServiceResult<T> result, CapturedRequest sent)
    {
        var json = JsonSerializer.Serialize(ServiceResultEnvelope<T>.From(result), ApiJson.Options);
        return new HttpClient(new StubHandler(async request =>
        {
            sent.Method = request.Method;
            sent.Path = request.RequestUri?.AbsolutePath;
            sent.Body = request.Content is null ? null : await request.Content.ReadAsStringAsync();
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }))
        {
            BaseAddress = new Uri("http://127.0.0.1:5039/")
        };
    }

    private static AuthClient EmptyAuth() =>
        new(new HttpClient(new StubHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized)))));

    private static ClaimsPrincipal Principal(
        Guid userId, Guid tenantId, Tier tier, string role, string username) =>
        new(new ClaimsIdentity(
        [
            new Claim(TenantRequestIdentity.SubjectClaim, userId.ToString()),
            new Claim(TenantRequestIdentity.NameClaim, username),
            new Claim(TenantRequestIdentity.RoleClaim, role),
            new Claim(TenantRequestIdentity.TenantIdClaim, tenantId.ToString()),
            new Claim(TenantRequestIdentity.TierClaim, tier.ToString())
        ], "Bearer", TenantRequestIdentity.NameClaim, TenantRequestIdentity.RoleClaim));

    private sealed class CapturedRequest
    {
        public HttpMethod? Method { get; set; }
        public string? Path { get; set; }
        public string? Body { get; set; }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) => respond(request);
    }

    private sealed class ThrowingDealService : IDealService
    {
        public Task<ServiceResult<IReadOnlyList<DealListItem>>> ListAsync() => throw new NotImplementedException();
        public Task<ServiceResult<AdminReviewQueue>> GetAdminReviewQueueAsync() => throw new NotImplementedException();
        public Task<ServiceResult<DealSummaryDto>> GetDealSummaryAsync(Guid dealId) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<DealSummaryDto>>> GetDealSummariesForContactAsync(Guid contactId) => throw new NotImplementedException();
        public Task<ServiceResult<bool>> RefreshDealStatusesAsync() => throw new NotImplementedException();
        public Task<ServiceResult<DealTerminationSummary>> GetTerminationSummaryAsync(Guid dealId) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<DealCandidateItem>>> ListCandidatesAsync() => throw new NotImplementedException();
        public Task<ServiceResult<DealListItem>> RequestClosedAsync(CreateDealRequest request) => throw new NotImplementedException();
        public Task<ServiceResult<DealListItem>> ConfirmClosedAsync(Guid dealId, ParcelStatus closingStatus) => throw new NotImplementedException();
        public Task<ServiceResult<DealListItem>> ReturnRequestAsync(Guid dealId, string? reviewNote = null) => throw new NotImplementedException();
        public Task<ServiceResult<DealListItem>> CancelDealAsync(Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount) => throw new NotImplementedException();
        public Task<ServiceResult<DealListItem>> DefaultDealAsync(Guid dealId, string reason, DealMoneyOutcome? moneyOutcome, decimal? refundedAmount) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<DealPaymentDto>>> GetPaymentsAsync(Guid dealId) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<PaymentListItem>>> ListPaymentsAsync(Guid dealId) => throw new NotImplementedException();
        public Task<ServiceResult<PaymentListItem>> RecordPaymentAsync(RecordPaymentRequest request) => throw new NotImplementedException();
        public Task<ServiceResult<PaymentListItem>> ConfirmPaymentAsync(Guid paymentId) => throw new NotImplementedException();
        public Task<ServiceResult<PaymentListItem>> ReturnPaymentAsync(Guid paymentId, string? reviewNote) => throw new NotImplementedException();
    }

    private sealed class ThrowingLandownerPayoutService : ILandownerPayoutService
    {
        public Task<ServiceResult<LandownerPayoutsSummary>> ListPayoutsForDealAsync(Guid dealId) => throw new NotImplementedException();
        public Task<ServiceResult<LandownerPayoutListItem>> RecordPayoutAsync(RecordLandownerPayoutRequest request) => throw new NotImplementedException();
    }

    private sealed class ThrowingDocumentService : IDocumentService
    {
        public Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForDealAsync(Guid dealId) => throw new NotImplementedException();
        public Task<ServiceResult<IReadOnlyList<DocumentListItem>>> ListForParcelAsync(Guid parcelId) => throw new NotImplementedException();
        public Task<ServiceResult<DocumentListItem>> AddForDealAsync(AddDealDocumentRequest request) => throw new NotImplementedException();
        public Task<ServiceResult<DocumentListItem>> AddForParcelAsync(AddParcelDocumentRequest request) => throw new NotImplementedException();
        public Task<ServiceResult<DocumentContent>> OpenAsync(Guid documentId) => throw new NotImplementedException();
        public Task<ServiceResult<bool>> RemoveAsync(Guid documentId) => throw new NotImplementedException();
    }
}
