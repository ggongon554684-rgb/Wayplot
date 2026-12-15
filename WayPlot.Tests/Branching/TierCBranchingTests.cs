using System.Data;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using WayPlot.Api.Auth;
using WayPlot.Api.Branching;
using WayPlot.api.Controllers.Admin.Branching;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Contracts.Common;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Entities;
using WayPlot.domain.Events;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Repositories;
using WayPlot.domain.Repositories.Admin.Admin;
using WayPlot.domain.Repositories.Staff.BusinessIntelligence;
using WayPlot.domain.Repositories.Staff.Campaigns;
using WayPlot.domain.Repositories.Staff.DataCollection;
using WayPlot.domain.Repositories.Admin.DealsPayments;
using WayPlot.domain.Repositories.Staff.DealsPayments;
using WayPlot.domain.Repositories.Staff.MainTransaction;
using WayPlot.domain.Services.Admin.Admin;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.DealsPayments;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.Tests.UI;
using WayPlot.Views.Shared.DataCollection;
using Xunit;

namespace WayPlot.Tests.Branching;

/// <summary>
/// Tier C Branching verification: BranchService CRUD & splits, per-branch commission calculation
/// override in CommissionService, BI branch roll-up & filtering, BranchesController auth attributes,
/// and ApiBranchService HTTP route contracts.
/// </summary>
public sealed class TierCBranchingTests
{
    private static readonly Guid MandaluyongId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AntipoloId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid AdminId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid ManagerId = Guid.Parse("44444444-4444-4444-4444-444444444444");
    private static readonly Guid AnaId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid BenId = Guid.Parse("66666666-6666-6666-6666-666666666666");

    [Fact]
    public async Task Branch_list_is_scoped_by_role_and_requires_tier_c()
    {
        var store = SeedBranchStore();

        var admin = CreateBranchService(store, Roles.TenantAdmin, Tier.C, AdminId);
        var adminList = await admin.ListAsync();
        Assert.True(adminList.Ok, adminList.Message);
        Assert.Equal(2, adminList.Value!.Count);

        var manager = CreateBranchService(store, Roles.BranchManager, Tier.C, ManagerId, MandaluyongId);
        var managerList = await manager.ListAsync();
        Assert.True(managerList.Ok, managerList.Message);
        var onlyOwn = Assert.Single(managerList.Value!);
        Assert.Equal("Mandaluyong", onlyOwn.Name);
        Assert.False(manager.CanManageBranches);

        // Tier B Tenant Admin is refused.
        var tierB = CreateBranchService(store, Roles.TenantAdmin, Tier.B, AdminId);
        var tierBList = await tierB.ListAsync();
        Assert.False(tierBList.Ok);
        Assert.Equal(BranchService.TierCOnlyMessage, tierBList.Message);

        // Agent and Super Admin are refused.
        var agent = CreateBranchService(store, Roles.Agent, Tier.C, AnaId, MandaluyongId);
        Assert.False((await agent.ListAsync()).Ok);

        var superAdmin = CreateBranchService(store, Roles.SuperAdmin, null, AdminId);
        Assert.False((await superAdmin.ListAsync()).Ok);
    }

    [Fact]
    public async Task Branch_detail_returns_agents_and_parcels_and_blocks_cross_branch_manager()
    {
        var store = SeedBranchStore();

        var manager = CreateBranchService(store, Roles.BranchManager, Tier.C, ManagerId, MandaluyongId);
        var own = await manager.GetDetailAsync(MandaluyongId);
        Assert.True(own.Ok, own.Message);
        Assert.Equal("Mandaluyong", own.Value!.Summary.Name);
        Assert.Equal(2, own.Value.Agents.Count);
        Assert.Single(own.Value.Parcels);

        var other = await manager.GetDetailAsync(AntipoloId);
        Assert.False(other.Ok);
        Assert.Contains("outside your access scope", other.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Branch_create_rename_and_deactivate_enforce_uniqueness_versions_and_blockers()
    {
        var store = SeedBranchStore();
        var events = new RecordingEvents();
        var admin = CreateBranchService(store, Roles.TenantAdmin, Tier.C, AdminId, events: events);

        // Duplicate name refused.
        var duplicate = await admin.CreateAsync(new CreateBranchRequest("Mandaluyong"));
        Assert.False(duplicate.Ok);
        Assert.Contains("already exists", duplicate.Message, StringComparison.OrdinalIgnoreCase);

        // Create new branch succeeds and dispatches BranchChanged.
        var created = await admin.CreateAsync(new CreateBranchRequest("Cebu Office"));
        Assert.True(created.Ok, created.Message);
        var newId = created.Value!.Id;
        Assert.Contains(events.Events, e => e is BranchChanged bc && bc.BranchId == newId);

        // Rename with stale version refused.
        var stale = await admin.RenameAsync(newId, new RenameBranchRequest("Cebu Main", ExpectedVersion: 99));
        Assert.False(stale.Ok);
        Assert.Contains("concurrently", stale.Message, StringComparison.OrdinalIgnoreCase);

        // Rename succeeds.
        var renamed = await admin.RenameAsync(newId, new RenameBranchRequest("Cebu Main", ExpectedVersion: created.Value.BranchVersion));
        Assert.True(renamed.Ok, renamed.Message);
        Assert.Equal("Cebu Main", renamed.Value!.Name);

        // Deactivate Mandaluyong is refused because active staff/parcels point to it.
        var mandaluyongVersion = store.Branches.First(b => b.Id == MandaluyongId).Version;
        var blocked = await admin.DeactivateAsync(MandaluyongId, new DeactivateBranchRequest(mandaluyongVersion));
        Assert.False(blocked.Ok);
        Assert.Contains("active staff", blocked.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("parcel", blocked.Message, StringComparison.OrdinalIgnoreCase);

        // Deactivate empty Cebu branch succeeds.
        var deactivated = await admin.DeactivateAsync(newId, new DeactivateBranchRequest(renamed.Value.BranchVersion));
        Assert.True(deactivated.Ok, deactivated.Message);
        Assert.True(store.Branches.First(b => b.Id == newId).IsDeleted);

        // Branch Manager cannot create, rename, deactivate, or save splits.
        var manager = CreateBranchService(store, Roles.BranchManager, Tier.C, ManagerId, MandaluyongId);
        Assert.False((await manager.CreateAsync(new CreateBranchRequest("Davao"))).Ok);
        Assert.False((await manager.RenameAsync(MandaluyongId, new RenameBranchRequest("New", 1))).Ok);
        Assert.False((await manager.DeactivateAsync(MandaluyongId, new DeactivateBranchRequest(1))).Ok);
        Assert.False((await manager.SaveSplitAsync(MandaluyongId, new SaveBranchSplitRequest(50, 30, 20, null))).Ok);
    }

    [Fact]
    public async Task SaveSplit_validates_100_percent_total_and_version_conflicts()
    {
        var store = SeedBranchStore();
        var admin = CreateBranchService(store, Roles.TenantAdmin, Tier.C, AdminId);

        var under = await admin.SaveSplitAsync(MandaluyongId, new SaveBranchSplitRequest(50m, 30m, 10m, null));
        Assert.False(under.Ok);
        Assert.Contains("90%", under.Message);
        Assert.Contains("Add 10%", under.Message);

        var negative = await admin.SaveSplitAsync(MandaluyongId, new SaveBranchSplitRequest(-10m, 60m, 50m, null));
        Assert.False(negative.Ok);

        var saved = await admin.SaveSplitAsync(MandaluyongId, new SaveBranchSplitRequest(50m, 30m, 20m, null));
        Assert.True(saved.Ok, saved.Message);
        Assert.Equal(50m, saved.Value!.CompanyPercent);
        Assert.Equal(30m, saved.Value.BranchPercent);
        Assert.Equal(20m, saved.Value.AgentPercent);

        // Stale version update is refused.
        var conflict = await admin.SaveSplitAsync(MandaluyongId, new SaveBranchSplitRequest(40m, 30m, 30m, ExpectedVersion: 99));
        Assert.False(conflict.Ok);
        Assert.Contains("concurrently", conflict.Message, StringComparison.OrdinalIgnoreCase);

        // Matching version update succeeds.
        var updated = await admin.SaveSplitAsync(
            MandaluyongId,
            new SaveBranchSplitRequest(45m, 25m, 30m, ExpectedVersion: saved.Value.SplitVersion));
        Assert.True(updated.Ok, updated.Message);
        Assert.Equal(45m, updated.Value!.CompanyPercent);
    }

    [Fact]
    public async Task CommissionService_applies_per_branch_split_when_configured_and_falls_back_otherwise()
    {
        var store = SeedBranchStore();
        // Workspace default is 60% agent / 40% company / 0% branch manager.
        // Mandaluyong overrides with 50% company / 30% branch manager / 20% agent.
        store.Splits.Add(new BranchCommissionSplit
        {
            BranchId = MandaluyongId,
            CompanyPercent = 50m,
            BranchPercent = 30m,
            AgentPercent = 20m,
            Version = 1
        });

        var contact = new Contact { FullName = "Buyer One" };
        var parcelMandaluyong = new Parcel { Label = "LOT-M1", BranchId = MandaluyongId };
        var leadMandaluyong = new Lead { Contact = contact, Parcel = parcelMandaluyong, BranchId = MandaluyongId };
        var dealMandaluyong = new Deal
        {
            Id = Guid.NewGuid(),
            Lead = leadMandaluyong,
            Contact = contact,
            Parcel = parcelMandaluyong,
            AgentStaffId = AnaId,
            BranchId = MandaluyongId,
            Price = 1_000_000m,
            Discount = 0m,
            Status = DealStatus.FullyPaid
        };

        var parcelAntipolo = new Parcel { Label = "LOT-A1", BranchId = AntipoloId };
        var leadAntipolo = new Lead { Contact = contact, Parcel = parcelAntipolo, BranchId = AntipoloId };
        var dealAntipolo = new Deal
        {
            Id = Guid.NewGuid(),
            Lead = leadAntipolo,
            Contact = contact,
            Parcel = parcelAntipolo,
            AgentStaffId = BenId,
            BranchId = AntipoloId,
            Price = 1_000_000m,
            Discount = 0m,
            Status = DealStatus.FullyPaid
        };
        store.Deals.Add(dealMandaluyong);
        store.Deals.Add(dealAntipolo);

        var user = new FakeCurrentUser(Roles.TenantAdmin, Tier.C, userId: AdminId);
        var features = new TenantFeatures(Tier.C);
        var commissions = new CommissionService(
            new FakeUowFactory(store),
            user,
            new FixedClock(),
            features,
            new TenantAccessPolicy(user),
            new RecordingEvents());

        // 5% commission on 1,000,000 = 50,000 total. ListAsync runs EnsureMissingFullyPaidAsync.
        var listResult = await commissions.ListAsync();
        Assert.True(listResult.Ok, listResult.Message);

        var mComms = store.Commissions.Where(c => c.DealId == dealMandaluyong.Id).ToList();
        Assert.Equal(3, mComms.Count);
        Assert.Equal(10_000m, mComms.Single(c => c.RecipientStaffId == AnaId).Amount);      // 20%
        Assert.Equal(15_000m, mComms.Single(c => c.RecipientStaffId == ManagerId).Amount);  // 30%
        Assert.Equal(25_000m, mComms.Single(c => c.RecipientKind == CommissionRecipientKind.Company).Amount); // 50%

        // Antipolo has NO branch split row -> falls back to workspace rule (60% Agent / 40% Company).
        var aComms = store.Commissions.Where(c => c.DealId == dealAntipolo.Id).ToList();
        Assert.Equal(2, aComms.Count);
        Assert.Equal(30_000m, aComms.Single(c => c.RecipientStaffId == BenId).Amount);      // 60%
        Assert.Equal(20_000m, aComms.Single(c => c.RecipientKind == CommissionRecipientKind.Company).Amount); // 40%
    }

    [Fact]
    public async Task BusinessIntelligence_tier_c_supports_branch_rollup_and_single_branch_filter()
    {
        var now = new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);
        var mandaluyong = new Branch { Id = MandaluyongId, Name = "Mandaluyong" };
        var antipolo = new Branch { Id = AntipoloId, Name = "Antipolo" };

        var dealM = new Deal
        {
            Id = Guid.NewGuid(),
            BranchId = MandaluyongId,
            AgentStaffId = AnaId,
            Price = 1_200_000m,
            Status = DealStatus.Current,
            ConfirmedAtUtc = now.AddDays(-5),
            Payments =
            [
                new Payment { Amount = 300_000m, Status = PaymentStatus.Confirmed, PaidAtUtc = now.AddDays(-3), Method = PaymentMethod.Cash, ReceiptNo = "R-M1" }
            ]
        };
        var dealA = new Deal
        {
            Id = Guid.NewGuid(),
            BranchId = AntipoloId,
            AgentStaffId = BenId,
            Price = 800_000m,
            Status = DealStatus.Current,
            ConfirmedAtUtc = now.AddDays(-4),
            Payments =
            [
                new Payment { Amount = 100_000m, Status = PaymentStatus.Confirmed, PaidAtUtc = now.AddDays(-2), Method = PaymentMethod.GCash, ReceiptNo = "R-A1" }
            ]
        };
        var staff = new List<Staff>
        {
            new() { Id = AnaId, FullName = "Ana", Role = Roles.Agent, BranchId = MandaluyongId, IsActive = true },
            new() { Id = BenId, FullName = "Ben", Role = Roles.Agent, BranchId = AntipoloId, IsActive = true }
        };

        var records = new BiRecords([dealM, dealA], [], [], [], staff)
        {
            Branches = [mandaluyong, antipolo]
        };
        var queries = new StubBiQueries(records);

        var adminC = new FakeCurrentUser(Roles.TenantAdmin, Tier.C, userId: AdminId);
        var biC = new BusinessIntelligenceService(
            queries, new TenantAccessPolicy(adminC), new FixedClock(now),
            new DefaultPipelineStageProvider(), adminC, new TenantFeatures(Tier.C));

        // 1. All-branches roll-up includes Branches list + branches-rollup chart & table.
        var rollup = await biC.LoadAsync(BiFilter.Default);
        Assert.True(rollup.Ok, rollup.Message);
        Assert.Equal(2, rollup.Value!.Branches.Count);
        Assert.Contains("all branches (roll-up)", rollup.Value.Caption);
        var chart = Assert.Single(rollup.Value.Charts, c => c.Key == "branches-rollup");
        Assert.Equal(["Mandaluyong", "Antipolo"], chart.Categories);
        Assert.Equal([300_000m, 100_000m], chart.Series[0].Values);
        var drilldown = rollup.Value.Find("branches-rollup");
        Assert.NotNull(drilldown);
        Assert.Equal(2, drilldown!.Rows.Count);
        Assert.Contains("Branches & splits", BiRowAnalysis.Build(drilldown, drilldown.Rows[0]));

        // 2. Filtering to Antipolo narrows agents, caption, and collections to Antipolo only.
        var antipoloOnly = await biC.LoadAsync(BiFilter.Default with { BranchId = AntipoloId });
        Assert.True(antipoloOnly.Ok, antipoloOnly.Message);
        Assert.Contains("branch: Antipolo", antipoloOnly.Value!.Caption);
        Assert.Single(antipoloOnly.Value.Agents, a => a.Name == "Ben");
        Assert.DoesNotContain(antipoloOnly.Value.Charts, c => c.Key == "branches-rollup");
        var collections = antipoloOnly.Value.Find("collections");
        Assert.Single(collections!.Rows);

        // 3. Tier B Tenant Admin cannot filter by branch.
        var adminB = new FakeCurrentUser(Roles.TenantAdmin, Tier.B, userId: AdminId);
        var biB = new BusinessIntelligenceService(
            queries, new TenantAccessPolicy(adminB), new FixedClock(now),
            new DefaultPipelineStageProvider(), adminB, new TenantFeatures(Tier.B));
        var deniedTierB = await biB.LoadAsync(BiFilter.Default with { BranchId = AntipoloId });
        Assert.False(deniedTierB.Ok);
        Assert.Equal(BusinessIntelligenceService.BranchFilterTierCOnlyMessage, deniedTierB.Message);

        // 4. Branch Manager cannot request another branch.
        var manager = new FakeCurrentUser(Roles.BranchManager, Tier.C, userId: ManagerId, branchId: MandaluyongId);
        var biMgr = new BusinessIntelligenceService(
            queries, new TenantAccessPolicy(manager), new FixedClock(now),
            new DefaultPipelineStageProvider(), manager, new TenantFeatures(Tier.C));
        var deniedMgr = await biMgr.LoadAsync(BiFilter.Default with { BranchId = AntipoloId });
        Assert.False(deniedMgr.Ok);
        Assert.Equal(BusinessIntelligenceService.OwnBranchOnlyMessage, deniedMgr.Message);
    }

    [Theory]
    [InlineData(nameof(BranchesController.ListAsync), Roles.TenantAdmin, true)]
    [InlineData(nameof(BranchesController.ListAsync), Roles.BranchManager, true)]
    [InlineData(nameof(BranchesController.ListAsync), Roles.Agent, false)]
    [InlineData(nameof(BranchesController.ListAsync), Roles.SuperAdmin, false)]
    [InlineData(nameof(BranchesController.GetDetailAsync), Roles.BranchManager, true)]
    [InlineData(nameof(BranchesController.CreateAsync), Roles.TenantAdmin, true)]
    [InlineData(nameof(BranchesController.CreateAsync), Roles.BranchManager, false)]
    [InlineData(nameof(BranchesController.RenameAsync), Roles.BranchManager, false)]
    [InlineData(nameof(BranchesController.DeactivateAsync), Roles.BranchManager, false)]
    [InlineData(nameof(BranchesController.SaveSplitAsync), Roles.TenantAdmin, true)]
    [InlineData(nameof(BranchesController.SaveSplitAsync), Roles.BranchManager, false)]
    public void BranchesController_authorize_attributes_enforce_role_boundary(
        string methodName, string role, bool expectedAllowed)
    {
        var method = typeof(BranchesController).GetMethod(methodName)!;
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>()!;
        var allowedRoles = (authorize.Roles ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        Assert.Equal(expectedAllowed, allowedRoles.Contains(role, StringComparer.Ordinal));
    }

    [Fact]
    public async Task ApiBranchService_calls_expected_routes_and_verbs()
    {
        var calls = new List<(string Method, string Path)>();
        var http = new HttpClient(new StubHandler(request =>
        {
            calls.Add((request.Method.Method, request.RequestUri!.AbsolutePath));
            var json = JsonSerializer.Serialize(
                ServiceResultEnvelope<object>.From(ServiceResult<object>.Fail("stub")), ApiJson.Options);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }))
        {
            BaseAddress = new Uri("http://127.0.0.1:5039/")
        };
        var user = new FakeCurrentUser(Roles.TenantAdmin, Tier.C, userId: AdminId);
        var client = new ApiBranchService(
            http,
            new AuthClient(http),
            user,
            new TenantAccessPolicy(user),
            new TenantFeatures(Tier.C));

        await client.ListAsync();
        await client.GetDetailAsync(MandaluyongId);
        await client.CreateAsync(new CreateBranchRequest("Cebu"));
        await client.RenameAsync(MandaluyongId, new RenameBranchRequest("Manila", 1));
        await client.DeactivateAsync(MandaluyongId, new DeactivateBranchRequest(1));
        await client.SaveSplitAsync(MandaluyongId, new SaveBranchSplitRequest(50, 30, 20, null));
        await client.TransferParcelBranchAsync(MandaluyongId, new TransferParcelBranchRequest(Guid.NewGuid(), AntipoloId));

        Assert.Equal(
            [
                ("GET", "/api/v1/branches"),
                ("GET", $"/api/v1/branches/{MandaluyongId}"),
                ("POST", "/api/v1/branches"),
                ("PUT", $"/api/v1/branches/{MandaluyongId}"),
                ("POST", $"/api/v1/branches/{MandaluyongId}/deactivate"),
                ("PUT", $"/api/v1/branches/{MandaluyongId}/split"),
                ("POST", $"/api/v1/branches/{MandaluyongId}/transfer-parcel")
            ],
            calls);
    }

    [Fact]
    public async Task TransferParcelBranch_moves_parcel_and_open_leads_and_assigns_target_agent()
    {
        var store = SeedBranchStore();
        var parcel = store.Parcels.Single();
        var openLead = new Lead { Id = Guid.NewGuid(), ParcelId = parcel.Id, Stage = LeadStage.New, BranchId = MandaluyongId, AssignedStaffId = AnaId };
        var lostLead = new Lead { Id = Guid.NewGuid(), ParcelId = parcel.Id, Stage = LeadStage.Lost, BranchId = MandaluyongId, AssignedStaffId = AnaId };
        store.Leads.AddRange([openLead, lostLead]);
        var events = new RecordingEvents();
        var admin = CreateBranchService(store, Roles.TenantAdmin, Tier.C, AdminId, events: events);

        var result = await admin.TransferParcelBranchAsync(
            MandaluyongId, new TransferParcelBranchRequest(parcel.Id, AntipoloId, BenId));

        Assert.True(result.Ok, result.Message);
        Assert.Equal(AntipoloId, parcel.BranchId);
        Assert.Equal(BenId, parcel.AssignedStaffId);
        Assert.Equal(AntipoloId, openLead.BranchId);
        Assert.Equal(BenId, openLead.AssignedStaffId);
        // A lost lead is history: it stays where it was.
        Assert.Equal(MandaluyongId, lostLead.BranchId);
        Assert.Equal(AnaId, lostLead.AssignedStaffId);
        Assert.Contains("1 open lead", result.Message);
        Assert.Contains(events.Events, e => e is ParcelChanged pc && pc.ParcelId == parcel.Id);
        Assert.Contains(events.Events, e => e is BranchChanged bc && bc.BranchId == AntipoloId);
    }

    [Fact]
    public async Task TransferParcelBranch_refuses_bad_requests_and_non_owners()
    {
        var store = SeedBranchStore();
        var parcel = store.Parcels.Single();
        var admin = CreateBranchService(store, Roles.TenantAdmin, Tier.C, AdminId);

        Assert.False((await admin.TransferParcelBranchAsync(
            MandaluyongId, new TransferParcelBranchRequest(parcel.Id, MandaluyongId))).Ok);
        Assert.False((await admin.TransferParcelBranchAsync(
            MandaluyongId, new TransferParcelBranchRequest(parcel.Id, Guid.NewGuid()))).Ok);
        var wrongSource = await admin.TransferParcelBranchAsync(
            AntipoloId, new TransferParcelBranchRequest(parcel.Id, MandaluyongId));
        Assert.False(wrongSource.Ok);
        Assert.Contains("does not belong", wrongSource.Message);

        // Ana is an Agent of Mandaluyong, not of the target branch.
        var wrongAgent = await admin.TransferParcelBranchAsync(
            MandaluyongId, new TransferParcelBranchRequest(parcel.Id, AntipoloId, AnaId));
        Assert.False(wrongAgent.Ok);
        Assert.Contains("target branch", wrongAgent.Message);

        var manager = CreateBranchService(store, Roles.BranchManager, Tier.C, ManagerId, MandaluyongId);
        Assert.False((await manager.TransferParcelBranchAsync(
            MandaluyongId, new TransferParcelBranchRequest(parcel.Id, AntipoloId))).Ok);
        var tierB = CreateBranchService(store, Roles.TenantAdmin, Tier.B, AdminId);
        Assert.False((await tierB.TransferParcelBranchAsync(
            MandaluyongId, new TransferParcelBranchRequest(parcel.Id, AntipoloId))).Ok);

        store.Deals.Add(new Deal { Id = Guid.NewGuid(), ParcelId = parcel.Id, BranchId = MandaluyongId, IsActive = true });
        var withDeal = await admin.TransferParcelBranchAsync(
            MandaluyongId, new TransferParcelBranchRequest(parcel.Id, AntipoloId));
        Assert.False(withDeal.Ok);
        Assert.Contains("active or pending deal", withDeal.Message);

        Assert.Equal(MandaluyongId, parcel.BranchId);
        Assert.Equal(AnaId, parcel.AssignedStaffId);
    }

    [Fact]
    public void TransferParcelBranch_endpoint_is_tenant_admin_only()
    {
        var method = typeof(BranchesController).GetMethods()
            .Single(candidate => candidate.GetCustomAttributes<Microsoft.AspNetCore.Mvc.HttpPostAttribute>()
                .Any(attribute => attribute.Template == "{id:guid}/transfer-parcel"));
        var authorize = method.GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorize);
        Assert.Equal(Roles.TenantAdmin, authorize!.Roles);
    }

    [Fact]
    public void StaffAccountDialog_shows_branch_picker_only_with_branches_and_requires_one_for_branch_manager()
    {
        using (var tierB = new WayPlot.Views.Admin.Admin.StaffAccountDialog("admin.b"))
            Assert.Null(FindByAccessibleName<ComboBox>(tierB, "Branch"));

        using var dialog = new WayPlot.Views.Admin.Admin.StaffAccountDialog("admin.c",
            [new BranchListItem(MandaluyongId, "Mandaluyong"), new BranchListItem(AntipoloId, "Antipolo")]);
        var branch = FindByAccessibleName<ComboBox>(dialog, "Branch");
        Assert.NotNull(branch);
        var role = AllControls(dialog).OfType<ComboBox>().First(combo => combo != branch);

        role.SelectedItem = Roles.Agent;
        Assert.Equal("(No branch)", branch!.Items[0]!.ToString());
        Assert.Equal(3, branch.Items.Count);

        role.SelectedItem = Roles.BranchManager;
        Assert.Equal(2, branch.Items.Count);
        Assert.DoesNotContain(branch.Items.Cast<object>(), item => item.ToString() == "(No branch)");
        Assert.NotNull(branch.SelectedItem);
    }

    private static IEnumerable<Control> AllControls(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(AllControls(child)));

    private static T? FindByAccessibleName<T>(Control root, string name) where T : Control =>
        AllControls(root).OfType<T>().FirstOrDefault(control => control.AccessibleName == name);

    private static T Field<T>(object target, string name) =>
        (T)target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;

    [Fact]
    public void BranchesView_renders_non_collapsed_header_and_split_cards_and_keeps_ampersand_literal()
    {
        using var view = new WayPlot.Views.Shared.Branching.BranchesView { Size = new Size(1366, 768) };
        view.CreateControl();
        view.PerformLayout();

        var headerCard = Field<WayPlot.UI.Controls.Card>(view, "headerCard");
        Assert.True(headerCard.Height >= 56, $"headerCard collapsed to {headerCard.Height}px.");
        Assert.True(headerCard.Content.Height >= 30, $"headerCard.Content collapsed to {headerCard.Content.Height}px.");
        foreach (var name in new[] { "btnNewBranch", "btnRename", "btnDeactivate", "btnTransferParcel", "btnRefresh", "txtSearch" })
        {
            var control = Field<Control>(view, name);
            Assert.True(control.Width > 0 && control.Height > 0, $"{name} has zero bounds {control.Bounds}.");
            Assert.True(control.Bottom <= headerCard.Content.ClientSize.Height + 2,
                $"{name} bottom ({control.Bottom}) clipped in headerCard.Content ({headerCard.Content.ClientSize.Height}).");
        }

        var splitCard = Field<WayPlot.UI.Controls.Card>(view, "splitCard");
        Assert.True(splitCard.Height >= 110, $"splitCard collapsed to {splitCard.Height}px.");
        Assert.True(splitCard.Content.Height >= 60, $"splitCard.Content collapsed to {splitCard.Content.Height}px.");
        foreach (var name in new[] { "lblSplitNote", "nudCompany", "nudBranchShare", "nudAgentShare", "btnSaveSplit" })
        {
            var control = Field<Control>(view, name);
            Assert.True(control.Width > 0 && control.Height > 0, $"{name} has zero bounds {control.Bounds}.");
            Assert.True(control.Bottom <= splitCard.Content.ClientSize.Height + 2,
                $"{name} bottom ({control.Bottom}) clipped in splitCard.Content ({splitCard.Content.ClientSize.Height}).");
        }

        var agentsCard = Field<WayPlot.UI.Controls.Card>(view, "agentsCard");
        var titleLabel = agentsCard.Controls.OfType<Label>().Single();
        Assert.Equal("Branch agents & manager", titleLabel.Text);
        Assert.False(titleLabel.UseMnemonic);
    }

    [Fact]
    public async Task PipelineBoard_tier_c_filters_by_branch_populates_branch_name_and_blocks_cross_branch_manager()
    {
        var store = SeedBranchStore();
        var contactA = new Contact { Id = Guid.NewGuid(), FullName = "Carlos Client", BranchId = MandaluyongId };
        var contactB = new Contact { Id = Guid.NewGuid(), FullName = "Dina Buyer", BranchId = AntipoloId };
        var parcelA = store.Parcels.Single();
        var parcelB = new Parcel { Id = Guid.NewGuid(), Label = "LOT-A1", Status = ParcelStatus.Available, AssignedStaffId = BenId, BranchId = AntipoloId, Price = 2_000_000m };
        store.Parcels.Add(parcelB);
        var now = new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);
        store.Leads.Add(new Lead
        {
            Id = Guid.NewGuid(),
            ContactId = contactA.Id,
            Contact = contactA,
            ParcelId = parcelA.Id,
            Parcel = parcelA,
            Stage = LeadStage.New,
            BranchId = MandaluyongId,
            AssignedStaffId = AnaId,
            LastActivityAtUtc = now
        });
        store.Leads.Add(new Lead
        {
            Id = Guid.NewGuid(),
            ContactId = contactB.Id,
            Contact = contactB,
            ParcelId = parcelB.Id,
            Parcel = parcelB,
            Stage = LeadStage.New,
            BranchId = AntipoloId,
            AssignedStaffId = BenId,
            LastActivityAtUtc = now
        });

        var admin = CreateLeadService(store, Roles.TenantAdmin, Tier.C, AdminId);
        var all = await admin.GetPipelineBoardAsync(new PipelineFilter());
        Assert.True(all.Ok, all.Message);
        var allCards = all.Value!.Columns.SelectMany(column => column.Cards).ToList();
        Assert.Equal(2, allCards.Count);
        Assert.Contains(allCards, card => card.BranchName == "Mandaluyong" && card.BranchId == MandaluyongId);
        Assert.Contains(allCards, card => card.BranchName == "Antipolo" && card.BranchId == AntipoloId);

        var filtered = await admin.GetPipelineBoardAsync(new PipelineFilter(BranchId: MandaluyongId));
        Assert.True(filtered.Ok, filtered.Message);
        var onlyCard = Assert.Single(filtered.Value!.Columns.SelectMany(column => column.Cards));
        Assert.Equal(MandaluyongId, onlyCard.BranchId);
        Assert.Equal("Mandaluyong", onlyCard.BranchName);

        var manager = CreateLeadService(store, Roles.BranchManager, Tier.C, ManagerId, MandaluyongId);
        var blocked = await manager.GetPipelineBoardAsync(new PipelineFilter(BranchId: AntipoloId));
        Assert.False(blocked.Ok);
        Assert.Equal("Branch Managers can view only their own branch.", blocked.Message);
    }

    [Fact]
    public void CreateStaffAccountRequest_branch_is_optional_and_trailing()
    {
        var withoutBranch = new CreateStaffAccountRequest("admin.c", "pw", "new.c", "New", Roles.Agent, "Demo#2026");
        Assert.Null(withoutBranch.BranchId);
        var withBranch = withoutBranch with { BranchId = MandaluyongId };
        var json = JsonSerializer.Serialize(withBranch, ApiJson.Options);
        var back = JsonSerializer.Deserialize<CreateStaffAccountRequest>(json, ApiJson.Options);
        Assert.Equal(MandaluyongId, back!.BranchId);
    }

    [Fact]
    public async Task ParcelMapPresenter_filters_map_and_archived_lots_by_branch_and_clears_selected_parcel_outside_branch()
    {
        var mandaluyongParcelId = Guid.NewGuid();
        var antipoloParcelId = Guid.NewGuid();
        var antipoloArchivedId = Guid.NewGuid();
        var mandaluyongArchivedId = Guid.NewGuid();
        var ownerId = Guid.NewGuid();

        static ParcelDto MakeParcel(Guid id, string label, Guid? branchId, double lat, double lng, bool isArchived = false) =>
            new(
                id, label, "", 250m, "Residential", 1_500_000m, 6_000m, 50_000m, 3.33m,
                isArchived ? ParcelStatus.Sold : ParcelStatus.Available,
                null, lat, lng, "TD-1", "T-1", "", "", Guid.Empty, "Landowner",
                UpdatedAtUtc: new DateTime(2026, 12, 10, 9, 0, 0, DateTimeKind.Utc),
                IsArchived: isArchived,
                BranchId: branchId);

        var parcelList = new List<ParcelDto>
        {
            MakeParcel(mandaluyongParcelId, "LOT-M1", MandaluyongId, 14.579, 121.035),
            MakeParcel(antipoloParcelId, "LOT-A1", AntipoloId, 14.587, 121.176),
            MakeParcel(mandaluyongArchivedId, "LOT-M-SOLD", MandaluyongId, 14.580, 121.036, isArchived: true),
            MakeParcel(antipoloArchivedId, "LOT-A-SOLD", AntipoloId, 14.588, 121.177, isArchived: true)
        };

        var fakeView = new RecordingParcelMapView();
        var user = new FakeCurrentUser(Roles.TenantAdmin, Tier.C, userId: AdminId);
        var presenter = new ParcelMapPresenter(
            fakeView,
            new StubParcelService(parcelList),
            new StubLeadService(),
            null!,
            null!,
            null!,
            null!,
            null!,
            new TenantAccessPolicy(user),
            user,
            new TenantFeatures(user),
            staff: new StubStaffService([
                new BranchListItem(MandaluyongId, "Mandaluyong"),
                new BranchListItem(AntipoloId, "Antipolo"),
                new BranchListItem(Guid.NewGuid(), "Cavite")
            ]));

        Assert.True(presenter.IsAdmin);
        Assert.True(presenter.HasBranching);
        var branches = await presenter.ListBranchesAsync();
        Assert.True(branches.Ok);
        Assert.Equal(3, branches.Value!.Count);

        await presenter.LoadAsync();
        Assert.Equal(2, fakeView.LastFeatureCount);
        Assert.Equal(2, fakeView.LastArchivedLots.Count);
        Assert.Contains("LOT-M1", fakeView.LastFeatureCollectionJson);
        Assert.Contains("LOT-A1", fakeView.LastFeatureCollectionJson);

        await presenter.SelectAsync(antipoloParcelId);
        Assert.Equal(antipoloParcelId, fakeView.ShownParcel?.Id);

        // Filtering to Mandaluyong hides Antipolo lots (map + archive) and clears the Antipolo selection.
        presenter.SetBranchFilter(MandaluyongId);
        Assert.Equal(MandaluyongId, presenter.SelectedBranchId);
        Assert.Equal(1, fakeView.LastFeatureCount);
        Assert.Contains("LOT-M1", fakeView.LastFeatureCollectionJson);
        Assert.DoesNotContain("LOT-A1", fakeView.LastFeatureCollectionJson);
        Assert.Single(fakeView.LastArchivedLots);
        Assert.Equal("LOT-M-SOLD", fakeView.LastArchivedLots[0].Label);
        Assert.Null(fakeView.ShownParcel);

        // Reloading preserves the active branch filter.
        await presenter.LoadAsync();
        Assert.Equal(1, fakeView.LastFeatureCount);
        Assert.Contains("LOT-M1", fakeView.LastFeatureCollectionJson);
        Assert.DoesNotContain("LOT-A1", fakeView.LastFeatureCollectionJson);

        // Branch with zero plotted parcels shows the branch-specific empty message.
        var emptyBranchId = Guid.NewGuid();
        presenter.SetBranchFilter(emptyBranchId);
        Assert.Equal(0, fakeView.LastFeatureCount);
        Assert.Empty(fakeView.LastArchivedLots);
        Assert.Equal("No parcels in this branch have a map position yet.", fakeView.LastMessage);

        // Clearing back to All branches restores everything.
        presenter.SetBranchFilter(null);
        Assert.Equal(2, fakeView.LastFeatureCount);
        Assert.Equal(2, fakeView.LastArchivedLots.Count);
    }

    [Fact]
    public void ParcelMapView_shows_branch_filter_only_for_tier_c_tenant_admin()
    {
        static ParcelMapPresenter PresenterFor(string role, Tier tier, Guid? branchId = null)
        {
            var user = new FakeCurrentUser(role, tier, userId: Guid.NewGuid(), branchId: branchId);
            return new ParcelMapPresenter(
                null!, null!, null!, null!, null!, null!, null!, null!,
                new TenantAccessPolicy(user),
                user,
                new TenantFeatures(user));
        }

        using var tierCAdmin = new ParcelMapView();
        tierCAdmin.Presenter = PresenterFor(Roles.TenantAdmin, Tier.C);
        Assert.True(FindByName<ComboBox>(tierCAdmin, "cboBranchFilter")!.Visible);
        Assert.True(FindByName<Label>(tierCAdmin, "lblBranchFilter")!.Visible);

        using var tierBAdmin = new ParcelMapView();
        tierBAdmin.Presenter = PresenterFor(Roles.TenantAdmin, Tier.B);
        Assert.False(FindByName<ComboBox>(tierBAdmin, "cboBranchFilter")!.Visible);

        using var tierAAdmin = new ParcelMapView();
        tierAAdmin.Presenter = PresenterFor(Roles.TenantAdmin, Tier.A);
        Assert.False(FindByName<ComboBox>(tierAAdmin, "cboBranchFilter")!.Visible);

        using var tierCManager = new ParcelMapView();
        tierCManager.Presenter = PresenterFor(Roles.BranchManager, Tier.C, MandaluyongId);
        Assert.False(FindByName<ComboBox>(tierCManager, "cboBranchFilter")!.Visible);

        using var tierCAgent = new ParcelMapView();
        tierCAgent.Presenter = PresenterFor(Roles.Agent, Tier.C, MandaluyongId);
        Assert.False(FindByName<ComboBox>(tierCAgent, "cboBranchFilter")!.Visible);
    }

    private static T? FindByName<T>(Control root, string name) where T : Control =>
        AllControls(root).OfType<T>().FirstOrDefault(control => control.Name == name);

    // ---- Helpers -------------------------------------------------------------------------------

    private static LeadService CreateLeadService(
        FakeStore store,
        string role,
        Tier? tier,
        Guid userId,
        Guid? branchId = null)
    {
        var user = new FakeCurrentUser(role, tier, userId: userId, branchId: branchId);
        return new LeadService(
            new FakeUowFactory(store),
            new RecordingEvents(),
            user,
            new FixedClock(),
            new TenantAccessPolicy(user),
            new DefaultPipelineStageProvider(),
            TimeProvider.System,
            new TenantFeatures(user));
    }

    private static BranchService CreateBranchService(
        FakeStore store,
        string role,
        Tier? tier,
        Guid userId,
        Guid? branchId = null,
        RecordingEvents? events = null)
    {
        var user = new FakeCurrentUser(role, tier, userId: userId, branchId: branchId);
        return new BranchService(
            new FakeUowFactory(store),
            user,
            new TenantAccessPolicy(user),
            new TenantFeatures(user),
            new FixedClock(),
            events ?? new RecordingEvents());
    }

    private static FakeStore SeedBranchStore()
    {
        var store = new FakeStore();
        store.Branches.Add(new Branch { Id = MandaluyongId, Name = "Mandaluyong", Version = 1 });
        store.Branches.Add(new Branch { Id = AntipoloId, Name = "Antipolo", Version = 1 });
        store.Staff.Add(new Staff { Id = ManagerId, UserId = ManagerId, Username = "mgr.mandaluyong.c", FullName = "Maria Manager", Role = Roles.BranchManager, BranchId = MandaluyongId, IsActive = true });
        store.Staff.Add(new Staff { Id = AnaId, UserId = AnaId, Username = "ana.c", FullName = "Ana", Role = Roles.Agent, BranchId = MandaluyongId, IsActive = true });
        store.Staff.Add(new Staff { Id = BenId, UserId = BenId, Username = "ben.c", FullName = "Ben", Role = Roles.Agent, BranchId = AntipoloId, IsActive = true });
        store.Parcels.Add(new Parcel { Id = Guid.NewGuid(), Label = "LOT-M1", Status = ParcelStatus.Available, AssignedStaffId = AnaId, BranchId = MandaluyongId, Price = 1_500_000m });
        store.RuleVersions.Add(new CommissionRuleVersionRecord
        {
            RuleVersion = 1,
            ChangedAtUtc = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc),
            ChangedBy = "Admin",
            CommissionType = CommissionCalculationType.Percent,
            CommissionAmount = 5m,
            AgentSharePercent = 60m,
            CompanySharePercent = 40m,
            BranchManagerSharePercent = 0m,
            ReferralType = CommissionCalculationType.Fixed,
            ReferralAmount = 5_000m,
            PayableTiming = CommissionPayableTiming.AfterDownPayment
        });
        return store;
    }

    private sealed class FakeStore
    {
        public List<Branch> Branches { get; } = [];
        public List<BranchCommissionSplit> Splits { get; } = [];
        public List<Staff> Staff { get; } = [];
        public List<Parcel> Parcels { get; } = [];
        public List<Lead> Leads { get; } = [];
        public List<Deal> Deals { get; } = [];
        public List<Commission> Commissions { get; } = [];
        public List<CommissionRuleVersionRecord> RuleVersions { get; } = [];
    }

    private sealed class FakeUowFactory(FakeStore store) : ITenantUnitOfWorkFactory
    {
        public ITenantUnitOfWork Create() => new FakeUnitOfWork(store);
    }

    private sealed class FakeUnitOfWork(FakeStore store) : ITenantUnitOfWork
    {
        public IOwnerRepository Owners => throw new NotSupportedException();
        public IParcelRepository Parcels { get; } = new FakeParcelRepo(store);
        public IUtilityRepository Utilities => throw new NotSupportedException();
        public IParcelPhotoRepository ParcelPhotos => throw new NotSupportedException();
        public IDocumentRepository Documents => throw new NotSupportedException();
        public IContactRepository Contacts => throw new NotSupportedException();
        public IExternalReferrerRepository ExternalReferrers => throw new NotSupportedException();
        public IStaffRepository Staff { get; } = new FakeStaffRepo(store);
        public IBranchRepository Branches { get; } = new FakeBranchRepo(store);
        public ISettingRepository Settings { get; } = new FakeSettingRepo();
        public IActionDismissalRepository ActionDismissals => throw new NotSupportedException();
        public ILeadRepository Leads { get; } = new FakeLeadRepo(store);
        public IInteractionRepository Interactions { get; } = new FakeInteractionRepo();
        public IStageHistoryRepository StageHistories { get; } = new FakeStageHistoryRepo();
        public IDuplicateInquiryRepository DuplicateInquiries => throw new NotSupportedException();
        public IDealRepository Deals { get; } = new FakeDealRepo(store);
        public IPaymentRepository Payments => throw new NotSupportedException();
        public ILandownerPayoutRepository LandownerPayouts => throw new NotSupportedException();
        public ICommissionRepository Commissions { get; } = new FakeCommissionRepo(store);
        public ICommissionRuleRepository CommissionRules { get; } = new FakeRuleRepo(store);
        public IReferralBonusRepository ReferralBonuses { get; } = new FakeBonusRepo();
        public ICampaignRepository Campaigns => throw new NotSupportedException();
        public IMessageLogRepository MessageLogs => throw new NotSupportedException();
        public IServiceCaseRepository ServiceCases => throw new NotSupportedException();

        public Task<int> SaveAsync()
        {
            foreach (var b in store.Branches) b.Version++;
            foreach (var s in store.Splits) s.Version++;
            return Task.FromResult(1);
        }

        public Task ExecuteInTransactionAsync(Func<Task> operation) => operation();
        public Task ExecuteInTransactionAsync(Func<Task> operation, IsolationLevel isolationLevel) => operation();
        public Task<bool> AcquirePipelineStagesLockAsync() => Task.FromResult(true);
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeBranchRepo(FakeStore store) : IBranchRepository
    {
        public Task<Branch?> GetAsync(Guid branchId) =>
            Task.FromResult(store.Branches.FirstOrDefault(b => b.Id == branchId && !b.IsDeleted));
        public Task<IReadOnlyList<Branch>> ListAsync() =>
            Task.FromResult<IReadOnlyList<Branch>>(store.Branches.Where(b => !b.IsDeleted).OrderBy(b => b.Name).ToList());
        public Task<bool> ExistsAsync(Guid branchId) =>
            Task.FromResult(store.Branches.Any(b => b.Id == branchId && !b.IsDeleted));
        public Task<bool> NameExistsAsync(string name, Guid? exceptBranchId = null) =>
            Task.FromResult(store.Branches.Any(b => !b.IsDeleted
                && string.Equals(b.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)
                && (exceptBranchId is null || b.Id != exceptBranchId.Value)));
        public void Add(Branch branch) => store.Branches.Add(branch);
        public Task<BranchCommissionSplit?> GetSplitAsync(Guid branchId) =>
            Task.FromResult(store.Splits.FirstOrDefault(s => s.BranchId == branchId && !s.IsDeleted));
        public Task<IReadOnlyList<BranchCommissionSplit>> ListSplitsAsync() =>
            Task.FromResult<IReadOnlyList<BranchCommissionSplit>>(store.Splits.Where(s => !s.IsDeleted).ToList());
        public void AddSplit(BranchCommissionSplit split) => store.Splits.Add(split);
    }

    private sealed class FakeStaffRepo(FakeStore store) : IStaffRepository
    {
        public Task<Staff?> GetAsync(Guid staffId) => Task.FromResult(store.Staff.FirstOrDefault(s => s.Id == staffId));
        public Task<IReadOnlyList<Staff>> ListAsync(TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Staff>>(scope?.Kind == TenantDataScopeKind.Branch
                ? store.Staff.Where(s => s.BranchId == scope.Value.BranchId).ToList()
                : store.Staff.ToList());
        public Task<IReadOnlyList<Staff>> ListActiveAgentsAsync() =>
            Task.FromResult<IReadOnlyList<Staff>>(store.Staff.Where(s => s.IsActive && s.Role == Roles.Agent).ToList());
        public Task<bool> IsActiveAgentAsync(Guid staffId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveReferralStaffAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Staff>> ListActiveBranchManagersAsync(Guid branchId) =>
            Task.FromResult<IReadOnlyList<Staff>>(store.Staff
                .Where(s => s.IsActive && s.Role == Roles.BranchManager && s.BranchId == branchId).ToList());
        public Task<IReadOnlyList<Staff>> ListByIdsAsync(IReadOnlyCollection<Guid> staffIds) =>
            Task.FromResult<IReadOnlyList<Staff>>(store.Staff.Where(s => staffIds.Contains(s.Id)).ToList());
        public Task<bool> IsActiveReferralStaffAsync(Guid staffId) => throw new NotSupportedException();
        public Task<int> CountActiveTenantAdminsAsync() => throw new NotSupportedException();
    }

    private sealed class FakeParcelRepo(FakeStore store) : IParcelRepository
    {
        public Task<Parcel?> GetAsync(Guid id) => Task.FromResult(store.Parcels.FirstOrDefault(p => p.Id == id));
        public Task<IReadOnlyList<Parcel>> ListAsync() => Task.FromResult<IReadOnlyList<Parcel>>(store.Parcels.ToList());
        public Task<IReadOnlyList<Parcel>> ListVisibleToAsync(TenantDataScope scope) =>
            Task.FromResult<IReadOnlyList<Parcel>>(scope.Kind == TenantDataScopeKind.Branch
                ? store.Parcels.Where(p => p.BranchId == scope.BranchId).ToList()
                : store.Parcels.ToList());
        public Task<IReadOnlyList<ParcelFilterOption>> ListFilterOptionsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<ParcelAssignmentInfo>> ListAssignmentInfoAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListOwnerIdsAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<bool> LabelExistsAsync(string label, Guid? exceptParcelId = null) => throw new NotSupportedException();
        public Task<bool> HasNonArchivedForOwnerAsync(Guid ownerId) => throw new NotSupportedException();
        public void Add(Parcel parcel) => throw new NotSupportedException();
        public void Touch(Parcel parcel) => parcel.Version++;
    }

    private sealed class FakeLeadRepo(FakeStore store) : ILeadRepository
    {
        public Task<IReadOnlyList<Lead>> ListAsync(LeadStage? stage, string? search, Guid? assignedStaffId = null, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>(scope?.Kind == TenantDataScopeKind.Branch
                ? store.Leads.Where(l => l.BranchId == scope.Value.BranchId).ToList()
                : store.Leads.ToList());
        public Task<Lead?> GetAsync(Guid id, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<Lead?> GetForDisplayAsync(Guid id, TenantDataScope? scope = null) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<int> CountOpenByStageAsync(LeadStage stage) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByParcelAsync(Guid parcelId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>(store.Leads.Where(l => l.ParcelId == parcelId).ToList());
        public Task<IReadOnlyList<LeadStage>> ListStagesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<Lead?> GetLatestActiveForContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<bool> ActiveLeadExistsAsync(Guid contactId, Guid parcelId) => throw new NotSupportedException();
        public Task<bool> AnotherLeadInNegotiationAsync(Guid parcelId, Guid exceptLeadId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Lead>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Lead>>(store.Leads.Where(l => l.ContactId == contactId).ToList());
        public void Add(Lead lead) => throw new NotSupportedException();
    }

    private sealed class FakeDealRepo(FakeStore store) : IDealRepository
    {
        public Task<IReadOnlyList<Deal>> ListAsync(Guid? agentStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<Deal>>(branchId is null
                ? store.Deals.ToList()
                : store.Deals.Where(d => d.BranchId == branchId).ToList());
        public Task<Deal?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<DealDocumentAccess?> GetDocumentAccessAsync(Guid id) => throw new NotSupportedException();
        public Task<Deal?> GetForDocumentMutationAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListForRemindersAsync(TenantDataScope scope) => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListFullyPaidMissingCommissionAsync() =>
            Task.FromResult<IReadOnlyList<Deal>>(store.Deals
                .Where(d => d.Status == DealStatus.FullyPaid && !store.Commissions.Any(c => c.DealId == d.Id))
                .ToList());
        public Task<bool> ActiveForParcelExistsAsync(Guid parcelId) =>
            Task.FromResult(store.Deals.Any(d => d.ParcelId == parcelId && d.IsActive));
        public Task<Deal?> GetActiveForParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<bool> HasOtherLiveDealForContactAsync(Guid contactId, Guid exceptDealId) => throw new NotSupportedException();
        public Task<IReadOnlyList<DealStatus>> ListStatusesByParcelAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<IReadOnlyList<Guid>> ListFullyPaidParcelIdsAsync() => throw new NotSupportedException();
        public Task<IReadOnlyList<Deal>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<Deal>>(store.Deals.Where(d => d.LeadId == leadId).ToList());
        public Task<IReadOnlyList<Deal>> ListByContactAsync(Guid contactId, TenantDataScope? scope = null) => throw new NotSupportedException();
        public void Add(Deal deal) => throw new NotSupportedException();
        public void Touch(Deal deal) => throw new NotSupportedException();
    }

    private sealed class FakeCommissionRepo(FakeStore store) : ICommissionRepository
    {
        public Task<Commission?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<Commission>> ListAsync(Guid? recipientStaffId, Guid? branchId, bool includeCompanyShares) =>
            Task.FromResult<IReadOnlyList<Commission>>(store.Commissions.ToList());
        public Task<IReadOnlyList<Commission>> ListByDealAsync(Guid dealId) => throw new NotSupportedException();
        public Task<bool> ExistsForDealAsync(Guid dealId) => Task.FromResult(store.Commissions.Any(c => c.DealId == dealId));
        public void Add(Commission commission)
        {
            commission.Deal = store.Deals.First(d => d.Id == commission.DealId);
            store.Commissions.Add(commission);
        }
    }

    private sealed class FakeRuleRepo(FakeStore store) : ICommissionRuleRepository
    {
        public Task<IReadOnlyList<CommissionRuleVersionRecord>> ListVersionsAsync() =>
            Task.FromResult<IReadOnlyList<CommissionRuleVersionRecord>>(store.RuleVersions.ToList());
        public void AddVersion(CommissionRuleVersionRecord version) => store.RuleVersions.Add(version);
    }

    private sealed class FakeBonusRepo : IReferralBonusRepository
    {
        public Task<ReferralBonus?> GetAsync(Guid id) => throw new NotSupportedException();
        public Task<IReadOnlyList<ReferralBonus>> ListAsync(Guid? referrerStaffId, Guid? branchId) =>
            Task.FromResult<IReadOnlyList<ReferralBonus>>([]);
        public Task<IReadOnlyList<ReferralBonus>> ListByDealAsync(Guid dealId) => throw new NotSupportedException();
        public Task<bool> ExistsForDealAsync(Guid dealId) => Task.FromResult(false);
        public void Add(ReferralBonus bonus) => throw new NotSupportedException();
    }

    private sealed class FakeSettingRepo : ISettingRepository
    {
        public Task<Setting?> GetForDisplayAsync(string key) => Task.FromResult<Setting?>(null);
        public Task<Setting?> GetByKeyAsync(string key) => Task.FromResult<Setting?>(null);
        public void Add(Setting setting) => throw new NotSupportedException();
    }

    private sealed class FakeInteractionRepo : IInteractionRepository
    {
        public Task<IReadOnlyList<Interaction>> ListAsync(Guid? leadId, InteractionType? type, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Interaction>>([]);
        public Task<IReadOnlyList<Interaction>> ListByLeadAsync(Guid leadId, TenantDataScope? scope = null) =>
            Task.FromResult<IReadOnlyList<Interaction>>([]);
        public void Add(Interaction interaction) => throw new NotSupportedException();
    }

    private sealed class FakeStageHistoryRepo : IStageHistoryRepository
    {
        public Task<IReadOnlyList<StageHistory>> ListByLeadAsync(Guid leadId) =>
            Task.FromResult<IReadOnlyList<StageHistory>>([]);
        public void Add(StageHistory history) => throw new NotSupportedException();
    }

    private sealed class StubBiQueries(BiRecords records) : IBusinessIntelligenceQueries
    {
        public Task<BiRecords> LoadAsync(
            TenantDataScope scope, Guid? caseAgentFilter = null, Guid? excludedCaseSubjectStaffId = null) =>
            Task.FromResult(records);
    }

    private sealed class RecordingEvents : IDomainEventDispatcher
    {
        public List<IDomainEvent> Events { get; } = [];
        public Task DispatchAsync(IDomainEvent domainEvent, CancellationToken ct = default)
        {
            Events.Add(domainEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedClock(DateTime? now = null) : IClock
    {
        public DateTime UtcNow => now ?? new DateTime(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            respond(request);
    }

    private sealed class RecordingParcelMapView : IParcelMapView
    {
        public bool IsDisposed => false;
        public string? LastMessage { get; private set; }
        public string LastFeatureCollectionJson { get; private set; } = string.Empty;
        public int LastFeatureCount { get; private set; }
        public IReadOnlyList<ParcelDto> LastArchivedLots { get; private set; } = [];
        public ParcelDto? ShownParcel { get; private set; }

        public void ShowMessage(string? text) => LastMessage = text;
        public void ShowParcelLoadError(string message) { }
        public void ClearParcelLoadError() { }
        public void ShowParcels(string featureCollectionJson, int featureCount, int unplotted)
        {
            LastFeatureCollectionJson = featureCollectionJson;
            LastFeatureCount = featureCount;
        }
        public void ShowArchivedLots(IReadOnlyList<ParcelDto> lots) => LastArchivedLots = lots;
        public void ShowArchiveNote(string? text) { }
        public void ShowParcel(ParcelDto parcel, IReadOnlyList<LeadDto>? leads) => ShownParcel = parcel;
        public void ShowLeadsError(string message) { }
        public void ShowParcelPromos(IReadOnlyList<WayPlot.domain.Contracts.Staff.Campaigns.ParcelCampaign> campaigns) { }
        public void ShowParcelPromosError(string message) { }
        public void HideParcelPromos() { }
        public void ClearParcel() => ShownParcel = null;
    }

    private sealed class StubParcelService(IReadOnlyList<ParcelDto> list) : IParcelService
    {
        public Task<ServiceResult<IReadOnlyList<ParcelDto>>> ListAsync() =>
            Task.FromResult(ServiceResult<IReadOnlyList<ParcelDto>>.Success(list));
        public Task<ServiceResult<OwnerDto>> CreateOwnerAsync(CreateOwnerRequest request) => throw new NotSupportedException();
        public Task<ServiceResult<OwnerDto>> UpdateOwnerAsync(UpdateOwnerRequest request) => throw new NotSupportedException();
        public Task<ServiceResult<bool>> ArchiveOwnerAsync(Guid ownerId) => throw new NotSupportedException();
        public Task<ServiceResult<IReadOnlyList<OwnerDto>>> ListOwnersAsync() => throw new NotSupportedException();
        public Task<ServiceResult<IReadOnlyList<ParcelAgentOption>>> ListActiveAgentsAsync() => throw new NotSupportedException();
        public Task<ServiceResult<ParcelDto>> CreateAsync(CreateParcelRequest request) => throw new NotSupportedException();
        public Task<ServiceResult<ParcelDto>> UpdateAsync(UpdateParcelRequest request) => throw new NotSupportedException();
        public Task<ServiceResult<ParcelDto>> ChangePriceAsync(ChangeParcelPriceRequest request) => throw new NotSupportedException();
        public Task<ServiceResult<ParcelDto>> ReassignAsync(ReassignParcelRequest request) => throw new NotSupportedException();
        public Task<ServiceResult<bool>> ArchiveAsync(Guid parcelId) => throw new NotSupportedException();
        public Task<ServiceResult<IReadOnlyList<ParcelFilterOption>>> ListFilterOptionsAsync() => throw new NotSupportedException();
        public Task<ServiceResult<ParcelDto>> GetAsync(Guid id) => throw new NotSupportedException();
    }

    private sealed class StubLeadService : ILeadService
    {
        public Task<ServiceResult<IReadOnlyList<LeadDto>>> ListByParcelAsync(Guid parcelId) =>
            Task.FromResult(ServiceResult<IReadOnlyList<LeadDto>>.Success([]));
        public Task<ServiceResult<LeadDto>> AttachContactToParcelAsync(AttachLeadRequest request) => throw new NotSupportedException();
        public Task<ServiceResult<IReadOnlyList<ContactLeadCardDto>>> ListByContactAsync(Guid contactId) => throw new NotSupportedException();
        public Task<ServiceResult<IReadOnlyList<LeadListItem>>> ListAsync(LeadStage? stage, string? search) => throw new NotSupportedException();
        public Task<ServiceResult<LeadFileDto>> GetFileAsync(Guid leadId) => throw new NotSupportedException();
        public Task<ServiceResult<Guid>> AddLeadForContactAsync(Guid contactId, Guid parcelId, string? note = null, Guid? assignToStaffId = null) => throw new NotSupportedException();
        public Task<ServiceResult<Guid>> SwitchLotAsync(Guid leadId, Guid newParcelId, string? reason = null) => throw new NotSupportedException();
        public Task<ServiceResult<PipelineBoardDto>> GetPipelineBoardAsync(PipelineFilter filter) => throw new NotSupportedException();
        public Task<ServiceResult<IReadOnlyList<LeadMoveOptionDto>>> GetAllowedMovesAsync(Guid leadId) => throw new NotSupportedException();
        public Task<ServiceResult<IReadOnlyList<TimelineItemDto>>> GetLeadTimelineAsync(Guid leadId) => throw new NotSupportedException();
        public Task<ServiceResult<bool>> SetAppointmentAsync(Guid leadId, DateTime? localDateTime) => throw new NotSupportedException();
        public Task<ServiceResult<bool>> ReassignLeadAsync(Guid leadId, Guid toStaffId, string? note = null) => throw new NotSupportedException();
        public Task<ServiceResult<bool>> ReassignContactAsync(Guid contactId, Guid toStaffId, bool includeOpenLeads) => throw new NotSupportedException();
        public Task<ServiceResult<ReassignmentSummary>> ReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId) => throw new NotSupportedException();
        public Task<ServiceResult<ReassignmentSummary>> PreviewReassignAllFromAgentAsync(Guid fromStaffId, Guid toStaffId) => throw new NotSupportedException();
        public Task<ServiceResult<LeadDto>> MoveStageAsync(MoveStageRequest request) => throw new NotSupportedException();
    }

    private sealed class StubStaffService(IReadOnlyList<BranchListItem> branches) : IStaffService
    {
        public Task<ServiceResult<IReadOnlyList<BranchListItem>>> ListBranchesAsync() =>
            Task.FromResult(ServiceResult<IReadOnlyList<BranchListItem>>.Success(branches));
        public Task<ServiceResult<IReadOnlyList<StaffListItem>>> ListStaffAsync() => throw new NotSupportedException();
        public Task<ServiceResult<bool>> DeactivateAsync(Guid staffId, int expectedVersion) => throw new NotSupportedException();
        public Task<ServiceResult<bool>> ReactivateAsync(Guid staffId, int expectedVersion) => throw new NotSupportedException();
        public Task<ServiceResult<bool>> ChangeBranchAsync(Guid staffId, Guid branchId, int expectedVersion) => throw new NotSupportedException();
    }
}
