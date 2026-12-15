using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Repositories;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.DataCollection;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.infrastructure.Data.Seed;

/// <summary>
/// Demo data for a tenant database. System-owned seed rows are written through the unit of work; user-facing
/// contact and lead workflows still use their services. Run it after login so audit fields identify the signed-in user.
/// </summary>
public sealed class TenantSeeder(
    ParcelService parcelService,
    ContactService contactService,
    LeadService leadService,
    DealService dealService,
    CommissionService commissionService,
    ITenantUnitOfWorkFactory uowFactory,
    ITenantDbContextFactory dbFactory,
    TenantSession session,
    SessionContext userSession,
    TenantAccessPolicy access,
    IPipelineStageProvider pipelineStages,
    Func<bool> isDevelopment)
{
    // ---- Fixed demo data (hand-written, so every run is identical) ----

    private const string DemoSeedStateKey = DemoSeedPolicy.StateKey;
    private const string DemoExpansionStateKey = DemoSeedPolicy.ExpansionStateKey;
    private const string DemoSeedInProgress = DemoSeedPolicy.InProgress;
    private const string DemoSeedComplete = DemoSeedPolicy.Complete;

    /// <summary>Returns the Davao City showcase center and subdivision prefix for a seeded demo database.</summary>
    public static (double Latitude, double Longitude, string SubdivisionPrefix) LocationForDatabase(
        string? databaseName, bool secondaryBranch = false) =>
        databaseName?.ToLowerInvariant() switch
        {
            "wayplot_tenanta" => (7.0920, 125.5340, "Catalunan"),
            "wayplot_tenantb" => (7.1360, 125.6190, "Cabantian"),
            "wayplot_tenantc" when secondaryBranch => (7.0910, 125.4980, "Mintal"),
            "wayplot_tenantc" => (7.0745, 125.5740, "Matina"),
            _ => (7.0920, 125.5340, "Davao")
        };

    /// <summary>Builds a closed GeoJSON Polygon around a WGS84 center using meter offsets.</summary>
    public static string BuildPolygonGeoJson(
        double centerLat, double centerLon, double x, double y, double width, double depth, Random? rnd = null)
    {
        var metersPerDegreeLon = 111_320.0 * Math.Cos(centerLat * Math.PI / 180.0);
        const double metersPerDegreeLat = 111_000.0;
        (double X, double Y)[] corners = [(x, y), (x + width, y), (x + width, y + depth), (x, y + depth)];

        var ring = new List<string>(5);
        foreach (var (cx, cy) in corners)
        {
            var jitterX = rnd is null ? 0.0 : (rnd.NextDouble() - 0.5) * 1.2;
            var jitterY = rnd is null ? 0.0 : (rnd.NextDouble() - 0.5) * 1.2;
            var longitude = centerLon + (cx + jitterX) / metersPerDegreeLon;
            var latitude = centerLat + (cy + jitterY) / metersPerDegreeLat;
            ring.Add("[" + longitude.ToString("F6", CultureInfo.InvariantCulture) + ","
                       + latitude.ToString("F6", CultureInfo.InvariantCulture) + "]");
        }
        ring.Add(ring[0]);

        return "{\"type\":\"Polygon\",\"coordinates\":[[" + string.Join(",", ring) + "]]}";
    }

    private enum SeedLeadPosition { New, First, Middle, Closing, Lost }

    /// <summary>One status per parcel: 7 Available, 3 Reserved, 2 Sold.</summary>
    private static readonly ParcelStatus[] ParcelStatuses =
    [
        ParcelStatus.Available, ParcelStatus.Available, ParcelStatus.Reserved, ParcelStatus.Available,
        ParcelStatus.Sold,      ParcelStatus.Available, ParcelStatus.Reserved, ParcelStatus.Available,
        ParcelStatus.Available, ParcelStatus.Sold,      ParcelStatus.Reserved, ParcelStatus.Available
    ];

    /// <summary>Lead positions per parcel (30 leads). Reserved parcels have one closing-stage lead.</summary>
    private static readonly SeedLeadPosition[][] LeadPlan =
    [
        [SeedLeadPosition.Middle, SeedLeadPosition.First, SeedLeadPosition.New],
        [SeedLeadPosition.First, SeedLeadPosition.New],
        [SeedLeadPosition.Closing, SeedLeadPosition.Middle, SeedLeadPosition.Lost],
        [SeedLeadPosition.Middle, SeedLeadPosition.New, SeedLeadPosition.New],
        [SeedLeadPosition.Lost, SeedLeadPosition.Lost],
        [SeedLeadPosition.First, SeedLeadPosition.New, SeedLeadPosition.Lost],
        [SeedLeadPosition.Closing, SeedLeadPosition.First, SeedLeadPosition.Lost],
        [SeedLeadPosition.Middle, SeedLeadPosition.First],
        [SeedLeadPosition.New, SeedLeadPosition.First, SeedLeadPosition.New],
        [SeedLeadPosition.Lost, SeedLeadPosition.Lost],
        [SeedLeadPosition.Closing, SeedLeadPosition.Middle, SeedLeadPosition.Lost],
        [SeedLeadPosition.New]
    ];

    private static readonly string[] ContactNames =
    [
        "Maria Santos", "Jose Reyes", "Ana Dizon", "Mark Anthony Cruz", "Liza Mendoza", "Paolo Bautista",
        "Grace Ramos", "Joel Navarro", "Cristina Aquino", "Ramon Castillo", "Bea Fernandez", "Noel Villareal",
        "Rina Soriano", "Allan Pascual", "Joy Manalo", "Dennis Ocampo", "Kristine Alvarez", "Rey Domingo",
        "Camille Tolentino", "Victor Salazar", "Jasmine Hernandez", "Edgar Gonzales", "Mylene Lim", "Arnel Padilla"
    ];

    private static readonly string[] AdditionalBuyerNames =
    [
        "Miguel Garcia", "Elena Rivera", "Rafael Torres", "Sofia Flores", "Gabriel Mendoza",
        "Isabel Cruz", "Daniel Ramos", "Camila Bautista", "Adrian Castillo", "Lucia Navarro",
        "Mateo Aquino", "Valentina Reyes", "Nicolas Dela Vega", "Bianca Santos", "Lorenzo Perez",
        "Andrea Villanueva", "Emilio Fernandez", "Carla Dominguez", "Joaquin Herrera", "Teresa Lim"
    ];

    private static readonly string[] ExpansionBuyerNames =
    [
        "Olivia Mercado", "Nathaniel Yu", "Patricia Ramos", "Lucas Garcia", "Isabella Torres",
        "Samuel Flores", "Mia Castillo", "Ethan Villanueva", "Chloe Herrera", "Gabriel Lim",
        "Ariana Dela Cruz", "Noah Mendoza", "Samantha Reyes", "Daniela Bautista", "Marco Aquino"
    ];

    private static readonly string[] PhonePrefixes = ["0917", "0918", "0927", "0905", "0956", "0998"];
    private static readonly LeadSource[] Sources = Enum.GetValues<LeadSource>();

    private static readonly string[] Descriptions =
    [
        "Corner lot near the main Davao subdivision road",
        "Interior lot on a quiet Davao street",
        "Near the subdivision clubhouse",
        "Elevated lot overlooking Davao City",
        "Rectangular lot near Diversion Road access",
        "Beside the neighborhood park"
    ];

    private static readonly string[] UtilitiesOptions =
    [
        "Water, electricity, internet",
        "Water and electricity",
        "Water, electricity, drainage",
        "Electricity only"
    ];

    private static readonly string[] RoadOptions =
    [
        "Concrete road, 6 m wide",
        "Concrete road, 8 m wide",
        "Gravel road, 6 m wide",
        "Barangay road, 5 m wide"
    ];

    private static readonly string[] LostReasons =
    [
        "Bought another lot", "Price was too high", "Financing fell through", "No longer interested"
    ];

    // ---- Public API ----

    /// <summary>
    /// True when this sign-in belongs to one of the three seeded demo tenants. The sign-in screen
    /// asks first, so a workspace created by registration approval never calls the seeder at all.
    /// </summary>
    public bool ShouldSeed => session.IsStarted && DemoSeedPolicy.ShouldSeed(session.DatabaseName);

    /// <summary>Seeds demo data only when Parcels is empty; a Tenant Admin prepares the full dataset.</summary>
    public async Task<RuleResult> SeedAsync(string? companyName)
    {
        if (!session.IsStarted)
            return RuleResult.Fail("Sign in first. The seeder needs an open tenant database.");

        // Only the seeded demo tenants have a demo dataset. A tenant created by registration
        // approval has a Tenant Admin and no Agent, so seeding it failed with an error the owner
        // could never clear. It opens empty and usable instead.
        if (!DemoSeedPolicy.IsDemoTenant(session.DatabaseName))
            return RuleResult.Success(DemoSeedPolicy.NotADemoTenantMessage);

        if (userSession.Role != Roles.TenantAdmin)
            return RuleResult.Success("The full demo dataset is prepared by a Tenant Admin.");

        var previousSystemOperation = userSession.IsSystemOperation;
        var previousBranchId = userSession.BranchId;
        userSession.IsSystemOperation = true;
        try
        {
            await using var lockContext = await AcquireSeedLockAsync();
            // A seed that stopped partway (a failure or a crash) leaves InProgress behind. It is read
            // as a seed that never ran, so a later sign-in tries again instead of being refused and
            // leaving the tenant half-seeded for ever.
            var expansionState = DemoSeedPolicy.UsableState(await lockContext.Settings.AsNoTracking()
                .Where(setting => setting.Key == DemoExpansionStateKey)
                .Select(setting => setting.Value)
                .FirstOrDefaultAsync());
            var parcelCount = await lockContext.Parcels.CountAsync();

            // Tier C branches, staff assignments and branch ownership are ensured on every
            // sign-in, not only while the tenant is empty: a workspace seeded before branches
            // existed would otherwise keep empty Branch Manager lists.
            if (userSession.Tier == Tier.C)
                await EnsureTierCBranchesAsync();

            var initialSeeded = false;
            var initialSeedMessage = string.Empty;
            if (parcelCount == 0)
            {
                await SetDemoSeedStateAsync(lockContext, DemoSeedInProgress);

                var initialSeed = await SeedCoreAsync(companyName);
                if (!initialSeed.Ok)
                    return initialSeed;
                initialSeeded = true;
                initialSeedMessage = initialSeed.Message;
                await SetDemoSeedStateAsync(lockContext, DemoSeedComplete);
            }

            if (!isDevelopment() || expansionState == DemoSeedComplete)
                return initialSeeded
                    ? RuleResult.Success(initialSeedMessage)
                    : RuleResult.Success("Demo data skipped: this tenant already has parcels.");

            await SetDemoSeedStateAsync(lockContext, DemoSeedInProgress, DemoExpansionStateKey);
            var expansion = await SeedAdditional40Async();
            await SetDemoSeedStateAsync(lockContext, DemoSeedComplete, DemoExpansionStateKey);

            if (initialSeeded)
                return RuleResult.Success($"{initialSeedMessage} Added 40 development demo records: 15 parcels, 15 contacts, and 10 leads.");
            return RuleResult.Success($"{expansion.Message} Added 40 development demo records: 15 parcels, 15 contacts, and 10 leads.");
        }
        catch (SeedFailure ex)
        {
            await ClearSeedStateAsync();
            return RuleResult.Fail($"Demo data stopped early. {ex.Message} Use Reset demo data to start clean.");
        }
        catch (Exception ex) when (ex is SqlException or DbUpdateException)
        {
            await ClearSeedStateAsync();
            return RuleResult.Fail("Demo data stopped early because the database refused a save. Use Reset demo data to start clean.");
        }
        catch (Exception)
        {
            await ClearSeedStateAsync();
            return RuleResult.Fail("Demo data could not be prepared. Use Reset demo data to start clean.");
        }
        finally
        {
            userSession.IsSystemOperation = previousSystemOperation;
            userSession.BranchId = previousBranchId;
        }
    }

    /// <summary>Clears this tenant's data (Staff and Settings stay) and seeds again. Destructive: the UI must confirm first.</summary>
    public async Task<RuleResult> ResetDemoDataAsync(string? companyName)
    {
        if (!isDevelopment())
            return RuleResult.Fail("Demo data reset is available only in Development.");

        var permission = access.RequireTenantAdmin("reset demo data");
        if (!permission.Ok)
            return RuleResult.Fail(permission.Message);

        if (!session.IsStarted)
            return RuleResult.Fail("Sign in first. The seeder needs an open tenant database.");

        try
        {
            await using (var db = dbFactory.Create(session.ConnectionString))
            {
                await using var tx = await db.Database.BeginTransactionAsync();

                // Children first (no cascading deletes). IgnoreQueryFilters so soft-deleted rows go too.
                await db.ActionDismissals.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.MessageLogs.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.CampaignAudienceMembers.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.CampaignPromotions.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.CampaignFilterParcels.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.CampaignFilterTemperatures.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Campaigns.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.ServiceCases.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.CommissionRuleAgentOverrides.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.CommissionRuleParcelOverrides.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.CommissionRuleVersions.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Payments.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Commissions.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.ReferralBonuses.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.DocumentData.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Documents.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.LandownerPayouts.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Deals.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.StageHistories.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Interactions.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Leads.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.DuplicateInquiries.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.ContactReferrals.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.ExternalReferrers.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.ParcelUtilities.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Utilities.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.ParcelPhotoData.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.ParcelPhotos.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Parcels.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Contacts.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Owners.IgnoreQueryFilters().ExecuteDeleteAsync();
                await db.Outbox.ExecuteDeleteAsync();
                await db.Settings.IgnoreQueryFilters()
                    .Where(setting => setting.Key == DemoSeedStateKey || setting.Key == DemoExpansionStateKey)
                    .ExecuteDeleteAsync();

                await tx.CommitAsync();
            }
        }
        catch (Exception ex) when (ex is SqlException or DbUpdateException)
        {
            return RuleResult.Fail("Could not clear the tenant data. Nothing was changed.");
        }

        return await SeedAsync(companyName);
    }

    // ---- Seeding steps ----

    private async Task EnsureTierCBranchesAsync()
    {
        await using var db = dbFactory.Create(session.ConnectionString);
        await TenantBranchProvisioner.EnsureTierCAsync(db);
    }

    private async Task<TenantDbContext> AcquireSeedLockAsync()
    {
        var db = dbFactory.Create(session.ConnectionString);
        try
        {
            await db.Database.OpenConnectionAsync();
            await using var command = db.Database.GetDbConnection().CreateCommand();
            command.CommandTimeout = 75;
            command.CommandText = "DECLARE @result int; EXEC @result = sys.sp_getapplock " +
                "@Resource = @resource, @LockMode = N'Exclusive', @LockOwner = N'Session', @LockTimeout = 60000; " +
                "SELECT @result;";
            System.Data.Common.DbParameter resource = command.CreateParameter();
            resource.ParameterName = "@resource";
            resource.Value = $"WayPlotDemoSeed:{userSession.TenantId ?? Guid.Empty:D}";
            command.Parameters.Add(resource);
            var result = Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
            if (result < 0)
                throw new InvalidOperationException("Could not acquire the tenant demo seed lock.");
            return db;
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Clears the seed marks after a failure, so the next sign-in is not refused and the workspace
    /// stays usable. Best effort: the failure that reached here may also block this write.
    /// </summary>
    private async Task ClearSeedStateAsync()
    {
        try
        {
            await using var db = dbFactory.Create(session.ConnectionString);
            await db.Settings.IgnoreQueryFilters()
                .Where(setting => setting.Key == DemoSeedStateKey || setting.Key == DemoExpansionStateKey)
                .ExecuteDeleteAsync();
        }
        catch (Exception ex) when (ex is SqlException or DbUpdateException or InvalidOperationException)
        {
            // The workspace still opens; the marks are only a guard against a seed running twice.
        }
    }

    private static async Task SetDemoSeedStateAsync(
        TenantDbContext db,
        string state,
        string key = DemoSeedStateKey)
    {
        var setting = await db.Settings.FirstOrDefaultAsync(item => item.Key == key);
        if (setting is null)
            db.Settings.Add(new Setting { Key = key, Value = state });
        else
            setting.Value = state;
        await db.SaveChangesAsync();
    }

    private async Task<RuleResult> SeedAdditional40Async()
    {
        await pipelineStages.EnsureLoadedAsync();
        if (userSession.Tier == Tier.C)
            await EnsureTierCBranchesAsync();

        IReadOnlyList<Staff> activeAgents;
        await using (var staffUow = uowFactory.Create())
            activeAgents = await staffUow.Staff.ListActiveAgentsAsync();
        var branchAgents = activeAgents
            .Where(agent => userSession.Tier != Tier.C || agent.BranchId is not null)
            .OrderBy(agent => agent.Username, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var distinctBranches = branchAgents
            .Where(agent => agent.BranchId is not null)
            .Select(agent => agent.BranchId!.Value)
            .Distinct()
            .Take(2)
            .ToList();
        var useSecondary = userSession.Tier == Tier.C && distinctBranches.Count > 1;
        var seedAgent = useSecondary
            ? branchAgents.First(agent => agent.BranchId == distinctBranches[1])
            : branchAgents.FirstOrDefault();
        if (seedAgent is null)
            throw new SeedFailure("An active Agent is required to seed the additional demo records.");
        userSession.BranchId = seedAgent.BranchId;

        var (centerLat, centerLon, prefix) = LocationForDatabase(session.DatabaseName, useSecondary);

        Owner? owner;
        await using (var ownerUow = uowFactory.Create())
            owner = (await ownerUow.Owners.ListAsync()).FirstOrDefault();
        if (owner is null)
            throw new SeedFailure("An existing owner is required to seed the additional demo parcels.");

        var rnd = new Random(4040);
        var parcels = new List<ParcelDto>();

        for (var i = 0; i < 15; i++)
        {
            var column = i % 4;
            var row = 8 + i / 4;
            var localRow = useSecondary ? i / 4 : row;
            var parcelIndex = ParcelStatuses.Length + AdditionalBuyerNames.Length + i;
            var area = 250m + rnd.Next(0, 31) * 5;
            var perSqm = 8_500 + rnd.Next(0, 11) * 500;
            var price = Math.Round(area * perSqm / 1000m, MidpointRounding.AwayFromZero) * 1000m;
            var fee = Math.Round(price * (rnd.Next(0, 2) == 0 ? 0.03m : 0.05m) / 1000m,
                MidpointRounding.AwayFromZero) * 1000m;
            var width = Math.Min(20.0, Math.Max(16 + rnd.Next(0, 5), (double)area / 23.0));
            var depth = (double)area / width;

            parcels.Add(await CreateSeedParcelAsync(new CreateParcelRequest(
                $"{prefix} Blk {row + 1} Lot {column + 1}",
                Descriptions[rnd.Next(Descriptions.Length)],
                area,
                rnd.Next(0, 2) == 0 ? "R-1" : "R-2",
                price,
                fee,
                BuildPolygonGeoJson(centerLat, centerLon, -52 + column * 26, -45 + localRow * 30, width, depth, rnd),
                null,
                null,
                $"TD-2026-{1000 + parcelIndex * 17:0000}",
                $"TCT-{210000 + parcelIndex * 331}",
                UtilitiesOptions[rnd.Next(UtilitiesOptions.Length)],
                RoadOptions[rnd.Next(RoadOptions.Length)],
                owner.Id,
                ParcelStatus.Available,
                seedAgent.Id)));
        }

        var contacts = new List<SeedContact>();
        for (var i = 0; i < ExpansionBuyerNames.Length; i++)
        {
            var name = ExpansionBuyerNames[i];
            var digits = $"0999800{i + 1:0000}";
            var phone = $"{digits[..4]} {digits[4..7]} {digits[7..]}";
            var created = Need(
                await contactService.CaptureAsync(new CaptureContactRequest(
                    name,
                    phone,
                    $"demo.expansion.buyer.{i + 1:000}@example.com",
                    Sources[i % Sources.Length],
                    ContactType.Customer,
                    ConsentSms: true,
                    ConsentEmail: true,
                    AssignedStaffId: seedAgent.Id)),
                $"Expansion contact {name}");
            if (created.MatchedExisting)
                throw new SeedFailure($"{name} was unexpectedly matched to an existing contact.");
            contacts.Add(new SeedContact(created.ContactId, name, phone, ContactType.Customer));
        }

        SeedLeadPosition[] leadPositions =
        [
            SeedLeadPosition.First, SeedLeadPosition.New, SeedLeadPosition.Middle, SeedLeadPosition.New,
            SeedLeadPosition.First, SeedLeadPosition.Middle, SeedLeadPosition.New, SeedLeadPosition.First,
            SeedLeadPosition.New, SeedLeadPosition.Middle
        ];
        for (var i = 0; i < leadPositions.Length; i++)
        {
            var lead = Need(
                await leadService.AttachContactToParcelAsync(
                    new AttachLeadRequest(contacts[i].Id, parcels[i].Id, seedAgent.Id)),
                $"Expansion lead for {contacts[i].FullName} on {parcels[i].Label}");
            await AdvanceAsync(lead.Id, leadPositions[i], parcels[i], rnd);
        }

        return RuleResult.Success("Additional demo records prepared.");
    }

    private async Task<RuleResult> SeedCoreAsync(string? companyName)
    {
        await pipelineStages.EnsureLoadedAsync();
        var rnd = new Random(2026);
        IReadOnlyList<Staff> activeAgents;
        await using (var staffUow = uowFactory.Create())
            activeAgents = await staffUow.Staff.ListActiveAgentsAsync();
        var seedAgent = activeAgents
            .Where(agent => userSession.Tier != Tier.C || agent.BranchId is not null)
            .OrderBy(agent => agent.Username, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
        if (seedAgent is null)
            throw new SeedFailure("An active Agent is required to seed demo leads and deals.");
        userSession.BranchId = seedAgent.BranchId;

        // 1. Three owners: the company itself and two landowners.
        var ownerRequests = new[]
        {
            new CreateOwnerRequest(string.IsNullOrWhiteSpace(companyName) ? "The company" : companyName.Trim(),
                "0917 555 0100", null, false),
            new CreateOwnerRequest("Rosario Dela Cruz", "0917 555 0141", "rosario.delacruz@example.com", true),
            new CreateOwnerRequest("Eduardo Villanueva", "0928 555 0172", null, true)
        };

        var owners = new List<OwnerDto>();
        foreach (var request in ownerRequests)
            owners.Add(Need(await parcelService.CreateOwnerAsync(request), $"Owner {request.Name}"));

        // 2. Twelve parcels in a 4 x 3 grid of lots around the Davao center point.
        var (centerLat, centerLon, prefix) = LocationForDatabase(session.DatabaseName, secondaryBranch: false);
        var parcels = new List<ParcelDto>();
        for (var i = 0; i < ParcelStatuses.Length; i++)
        {
            var column = i % 4;
            var row = i / 4;

            var area = 250m + rnd.Next(0, 31) * 5;                                   // 250 to 400 sq m
            var zoning = rnd.Next(0, 2) == 0 ? "R-1" : "R-2";
            var perSqm = 8_500 + rnd.Next(0, 11) * 500;
            var price = Math.Round(area * perSqm / 1000m, MidpointRounding.AwayFromZero) * 1000m;
            var fee = Math.Round(price * (rnd.Next(0, 2) == 0 ? 0.03m : 0.05m) / 1000m, MidpointRounding.AwayFromZero) * 1000m;

            var width = Math.Min(20.0, Math.Max(16 + rnd.Next(0, 5), (double)area / 23.0));
            var depth = (double)area / width;
            var geoJson = BuildPolygonGeoJson(centerLat, centerLon, -52 + column * 26, -45 + row * 30, width, depth, rnd);

            var label = $"{prefix} Blk {row + 1} Lot {column + 1}";
            var request = new CreateParcelRequest(
                label,
                Descriptions[rnd.Next(Descriptions.Length)],
                area, zoning, price, fee,
                geoJson, null, null,
                $"TD-2026-{1000 + i * 17:0000}",
                $"TCT-{210000 + i * 331}",
                UtilitiesOptions[rnd.Next(UtilitiesOptions.Length)],
                RoadOptions[rnd.Next(RoadOptions.Length)],
                owners[i % owners.Count].Id,
                ParcelStatuses[i],
                seedAgent.Id);

            parcels.Add(await CreateSeedParcelAsync(request));
        }

        // 3. Twenty-four contacts, with mixed consent and sources. Two are email-only.
        var contacts = new List<SeedContact>();
        var usedPhones = new HashSet<string>();
        for (var i = 0; i < ContactNames.Length; i++)
        {
            var name = ContactNames[i];
            var type = i % 6 == 5 ? ContactType.Landowner : ContactType.Customer;
            var emailOnly = i is 4 or 16;

            string? phone = null;
            if (!emailOnly)
            {
                string digits;
                do { digits = PhonePrefixes[rnd.Next(PhonePrefixes.Length)] + rnd.Next(1_000_000, 10_000_000); }
                while (!usedPhones.Add(digits));
                phone = $"{digits[..4]} {digits[4..7]} {digits[7..]}";
            }

            var hasEmail = emailOnly || i % 3 != 1;
            var parts = name.Split(' ');
            var email = hasEmail ? $"{parts[0]}.{parts[^1]}@example.com".ToLowerInvariant() : null;

            var consentSms = phone is not null && i % 4 < 2;
            var consentEmail = hasEmail && i % 2 == 0;
            var source = Sources[rnd.Next(Sources.Length)];

            var captured = Need(
                await contactService.CaptureAsync(new CaptureContactRequest(
                    name, phone, email, source, type, consentSms, consentEmail,
                    AssignedStaffId: seedAgent.Id)),
                $"Contact {name}");

            if (captured.MatchedExisting)
                throw new SeedFailure($"{name} was unexpectedly matched to an existing contact.");

            contacts.Add(new SeedContact(captured.ContactId, name, phone, type));
        }

        // 4. Thirty leads. Landowners are not buyers, so leads come from the other 20 contacts.
        var pool = Enumerable.Range(0, contacts.Count).Where(i => contacts[i].Type != ContactType.Landowner).ToList();
        for (var n = pool.Count - 1; n > 0; n--)
        {
            var k = rnd.Next(n + 1);
            (pool[n], pool[k]) = (pool[k], pool[n]);
        }

        var slot = 0;
        var leadCount = 0;
        var contactsWithActiveLead = new List<int>();

        for (var p = 0; p < ParcelStatuses.Length; p++)
        {
            foreach (var target in LeadPlan[p])
            {
                var contactIndex = pool[slot++ % pool.Count];   // a parcel never reaches the same contact twice
                var contact = contacts[contactIndex];

                var lead = Need(
                    await leadService.AttachContactToParcelAsync(
                        new AttachLeadRequest(contact.Id, parcels[p].Id, seedAgent.Id)),
                    $"Lead for {contact.FullName} on {parcels[p].Label}");
                leadCount++;

                await AdvanceAsync(lead.Id, target, parcels[p], rnd);

                if (target != SeedLeadPosition.Lost && !contactsWithActiveLead.Contains(contactIndex))
                    contactsWithActiveLead.Add(contactIndex);
            }
        }

        // 5. Prove the duplicate check: the same person comes back with the phone typed in another format.
        //    The service must NOT create a contact; it adds the inquiry to the existing lead's history.
        var duplicateSources = new[] { LeadSource.PhoneCall, LeadSource.WalkIn, LeadSource.Facebook };
        var duplicateCandidates = contactsWithActiveLead.Where(i => contacts[i].Phone is not null).Take(3).ToList();
        for (var d = 0; d < duplicateCandidates.Count; d++)
        {
            var original = contacts[duplicateCandidates[d]];
            var digits = PhoneNormalizer.Normalize(original.Phone)!;

            var retyped = d switch
            {
                0 => $"+63 {digits[1..4]} {digits[4..7]} {digits[7..]}",
                1 => digits[1..],
                _ => $"{digits[..4]}-{digits[4..7]}-{digits[7..]}"
            };

            var parts = original.FullName.Split(' ', 2);
            var nameVariant = parts.Length == 2 ? $"{parts[0][0]}. {parts[1]}" : original.FullName;

            var again = Need(
                await contactService.CaptureAsync(new CaptureContactRequest(
                    nameVariant, retyped, null, duplicateSources[d], ContactType.Customer, false, false,
                    "Asked again about the price and the viewing schedule.")),
                $"Duplicate capture for {original.FullName}");

            if (!again.MatchedExisting || !again.InquiryRecorded || again.ContactId != original.Id)
                throw new SeedFailure($"The duplicate check did not match {original.FullName}.");
        }

        var closedDealSeed = await SeedClosedDealBundleAsync(
            owners, seedAgent, usedPhones, rnd);
        parcels.AddRange(closedDealSeed.Parcels);
        contacts.AddRange(closedDealSeed.Contacts);
        leadCount += closedDealSeed.LeadCount;

        await SeedShowcaseExtrasAsync(parcels, contacts, seedAgent);

        var coreRecordCount = owners.Count + parcels.Count + contacts.Count + leadCount
            + closedDealSeed.DealCount + closedDealSeed.CommissionCount;
        return RuleResult.Success(
            $"Demo data created: {owners.Count} owners, {parcels.Count} parcels, {contacts.Count} contacts, " +
            $"{leadCount} leads, {closedDealSeed.DealCount} confirmed deals, " +
            $"{closedDealSeed.CommissionCount} commissions, {closedDealSeed.PaymentCount} confirmed payments " +
            $"({coreRecordCount} core records), {duplicateCandidates.Count} duplicate captures merged.");
    }

    private async Task<ClosedDealSeedSummary> SeedClosedDealBundleAsync(
        IReadOnlyList<OwnerDto> owners,
        Staff seedAgent,
        HashSet<string> usedPhones,
        Random rnd)
    {
        await EnsureDemoCommissionRulesAsync();

        var parcels = new List<ParcelDto>();
        var contacts = new List<SeedContact>();
        var leadCount = 0;
        var dealCount = 0;
        var commissionCount = 0;
        var paymentCount = 0;

        var (centerLat, centerLon, prefix) = LocationForDatabase(session.DatabaseName, secondaryBranch: false);

        for (var i = 0; i < AdditionalBuyerNames.Length; i++)
        {
            var row = 3 + i / 4;
            var column = i % 4;
            var area = 250m + rnd.Next(0, 31) * 5;
            var zoning = rnd.Next(0, 2) == 0 ? "R-1" : "R-2";
            var perSqm = 8_500 + rnd.Next(0, 11) * 500;
            var price = Math.Round(area * perSqm / 1000m, MidpointRounding.AwayFromZero) * 1000m;
            var fee = Math.Round(price * (rnd.Next(0, 2) == 0 ? 0.03m : 0.05m) / 1000m,
                MidpointRounding.AwayFromZero) * 1000m;
            var width = Math.Min(20.0, Math.Max(16 + rnd.Next(0, 5), (double)area / 23.0));
            var depth = (double)area / width;
            var parcelIndex = ParcelStatuses.Length + i;
            var parcelRequest = new CreateParcelRequest(
                $"{prefix} Blk {row + 1} Lot {column + 1}",
                Descriptions[rnd.Next(Descriptions.Length)],
                area,
                zoning,
                price,
                fee,
                BuildPolygonGeoJson(centerLat, centerLon, -52 + column * 26, -45 + row * 30, width, depth, rnd),
                null,
                null,
                $"TD-2026-{1000 + parcelIndex * 17:0000}",
                $"TCT-{210000 + parcelIndex * 331}",
                UtilitiesOptions[rnd.Next(UtilitiesOptions.Length)],
                RoadOptions[rnd.Next(RoadOptions.Length)],
                owners[(i + 1) % owners.Count].Id,
                ParcelStatus.Available,
                seedAgent.Id);
            var parcel = await CreateSeedParcelAsync(parcelRequest);
            parcels.Add(parcel);

            var name = AdditionalBuyerNames[i];
            string digits;
            do
            {
                digits = PhonePrefixes[rnd.Next(PhonePrefixes.Length)]
                    + rnd.Next(1_000_000, 10_000_000).ToString("D7", CultureInfo.InvariantCulture);
            }
            while (!usedPhones.Add(digits));
            var phone = $"{digits[..4]} {digits[4..7]} {digits[7..]}";
            var email = $"demo.buyer.{i + 1:000}@example.com";
            var created = Need(
                await contactService.CaptureAsync(new CaptureContactRequest(
                    name,
                    phone,
                    email,
                    Sources[rnd.Next(Sources.Length)],
                    ContactType.Customer,
                    ConsentSms: true,
                    ConsentEmail: true,
                    AssignedStaffId: seedAgent.Id)),
                $"Contact {name}");
            if (created.MatchedExisting)
                throw new SeedFailure($"{name} was unexpectedly matched to an existing contact.");
            contacts.Add(new SeedContact(created.ContactId, name, phone, ContactType.Customer));

            var lead = Need(
                await leadService.AttachContactToParcelAsync(
                    new AttachLeadRequest(created.ContactId, parcel.Id, seedAgent.Id)),
                $"Lead for {name} on {parcel.Label}");
            await AdvanceAsync(lead.Id, SeedLeadPosition.Closing, parcel, rnd);
            leadCount++;

            var requested = Need(
                await dealService.RequestClosedAsync(new CreateDealRequest(
                    lead.Id,
                    Price: null,
                    ReservationFee: parcel.ReservationFee)),
                $"Closed request for {name} on {parcel.Label}");
            var confirmed = Need(
                await dealService.ConfirmClosedAsync(requested.Id, ParcelStatus.Sold),
                $"Deal confirmation for {name} on {parcel.Label}");
            dealCount++;

            await using (var uow = uowFactory.Create())
                commissionCount += (await uow.Commissions.ListByDealAsync(confirmed.Id)).Count;

            var payment = Need(
                await dealService.RecordPaymentAsync(new RecordPaymentRequest(
                    confirmed.Id,
                    confirmed.ReservationFee,
                    DateTime.UtcNow,
                    PaymentMethod.Cash,
                    $"DEMO-CLOSED-2026-{i + 1:000}")),
                $"Payment for {name} on {parcel.Label}");
            Need(
                await dealService.ConfirmPaymentAsync(payment.Id),
                $"Payment confirmation for {name} on {parcel.Label}");
            paymentCount++;
        }

        return new ClosedDealSeedSummary(
            parcels, contacts, leadCount, dealCount, commissionCount, paymentCount);
    }

    private async Task EnsureDemoCommissionRulesAsync()
    {
        var current = Need(await commissionService.GetRulesAsync(), "Commission rules");
        if (current.Current is not null)
            return;

        Need(await commissionService.SaveRulesAsync(new CommissionRulesRequest(
            CommissionCalculationType.Percent,
            5m,
            70m,
            30m,
            0m,
            CommissionCalculationType.Fixed,
            1_000m,
            CommissionPayableTiming.OnConfirmation)), "Default demo commission rules");
    }

    private async Task<ParcelDto> CreateSeedParcelAsync(CreateParcelRequest request)
    {
        await using var uow = uowFactory.Create();
        var owner = await uow.Owners.GetAsync(request.OwnerId)
            ?? throw new SeedFailure($"Owner for parcel {request.Label} was not found.");

        var parcel = new Parcel
        {
            Label = request.Label.Trim(),
            Description = request.Description.Trim(),
            AreaSqm = request.AreaSqm,
            Zoning = request.Zoning.Trim(),
            Price = request.Price,
            ReservationFee = request.ReservationFee,
            Status = request.Status,
            GeoJson = request.GeoJson,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            TaxDeclarationNo = request.TaxDeclarationNo.Trim(),
            TitleNo = request.TitleNo.Trim(),
            RoadAccess = request.RoadAccess.Trim(),
            OwnerId = owner.Id,
            Owner = owner,
            AssignedStaffId = userSession.Role == Roles.Agent ? userSession.UserId : request.AssignedStaffId,
            BranchId = userSession.BranchId
        };

        uow.Parcels.Add(parcel);
        var utilityNames = ParcelUtilityNames.Parse(request.Utilities);
        if (utilityNames.Count > 0)
        {
            var existingUtilities = (await uow.Utilities.ListByNamesAsync(utilityNames))
                .ToDictionary(utility => utility.Name, StringComparer.OrdinalIgnoreCase);
            foreach (var name in utilityNames)
            {
                if (!existingUtilities.TryGetValue(name, out var utility))
                {
                    utility = new Utility { Name = name };
                    uow.Utilities.Add(utility);
                    existingUtilities[name] = utility;
                }
                var link = new ParcelUtility
                {
                    ParcelId = parcel.Id,
                    Parcel = parcel,
                    UtilityId = utility.Id,
                    Utility = utility
                };
                uow.Utilities.AddParcelUtility(link);
                parcel.ParcelUtilities.Add(link);
            }
        }
        await uow.SaveAsync();

        var pricePerSqm = parcel.AreaSqm > 0 ? Math.Round(parcel.Price / parcel.AreaSqm, 2) : 0m;
        var reservationPercent = parcel.Price > 0
            ? Math.Round(parcel.ReservationFee / parcel.Price * 100m, 2)
            : 0m;
        return new ParcelDto(
            parcel.Id, parcel.Label, parcel.Description, parcel.AreaSqm, parcel.Zoning, parcel.Price, pricePerSqm,
            parcel.ReservationFee, reservationPercent, parcel.Status, parcel.GeoJson, parcel.Latitude, parcel.Longitude,
            parcel.TaxDeclarationNo, parcel.TitleNo, ParcelUtilityNames.Format(parcel.ParcelUtilities), parcel.RoadAccess,
            owner.Id, owner.Name, owner.Phone, owner.Email, owner.ListingAgreementOnFile, parcel.AssignedStaffId);
    }

    /// <summary>Moves a new lead (stage New) to its target one legal step at a time, so StageHistory is complete.</summary>
    private async Task AdvanceAsync(Guid leadId, SeedLeadPosition target, ParcelDto parcel, Random rnd)
    {
        if (target == SeedLeadPosition.New)
            return;

        var activeStages = pipelineStages.GetConfiguration()
            .Where(stage => stage.IsActive)
            .OrderBy(stage => stage.SortOrder)
            .ToList();
        if (target == SeedLeadPosition.Lost)
        {
            if (activeStages[0].Stage != LeadStage.Negotiation)
                await MoveAsync(leadId, activeStages[0].Stage, "First call made.");
            var reason = parcel.Status == ParcelStatus.Sold
                ? "Parcel was sold to another buyer"
                : LostReasons[rnd.Next(LostReasons.Length)];
            await MoveAsync(leadId, LeadStage.Lost, reason, reason);
            return;
        }

        var targetIndex = target switch
        {
            SeedLeadPosition.First => activeStages.Count == 1
                && activeStages[0].Stage == LeadStage.Negotiation ? -1 : 0,
            SeedLeadPosition.Middle => activeStages.Count < 2 ? -1 : 1,
            SeedLeadPosition.Closing => activeStages.Count - 1,
            _ => throw new InvalidOperationException("The demo lead position is not supported.")
        };
        if (targetIndex < 0)
            return;
        for (var index = 0; index <= targetIndex; index++)
        {
            var isTarget = index == targetIndex;
            var note = isTarget
                ? target switch
                {
                    SeedLeadPosition.First => "First call made.",
                    SeedLeadPosition.Middle => "Site visit scheduled and done.",
                    SeedLeadPosition.Closing => "Price discussion started.",
                    _ => "Lead progressed."
                }
                : index == 0 ? "First call made."
                : index == 1 ? "Site visit done."
                : $"Progressed to {activeStages[index].Name}.";
            decimal? offer = isTarget && target == SeedLeadPosition.Closing
                ? OfferFor(parcel, rnd)
                : isTarget && target == SeedLeadPosition.Middle && rnd.Next(0, 2) == 0
                    ? OfferFor(parcel, rnd)
                    : null;
            await MoveAsync(leadId, activeStages[index].Stage, note, offer: offer);
        }
    }

    private async Task MoveAsync(Guid leadId, LeadStage to, string? note, string? lostReason = null, decimal? offer = null)
    {
        var result = await leadService.MoveStageAsync(new MoveStageRequest(leadId, to, note, lostReason, offer));
        if (!result.Ok)
            throw new SeedFailure(
                $"A lead could not move to {pipelineStages.GetDisplayName(to)}: {result.Message}");
    }

    /// <summary>An offer between 90% and 98% of the price, rounded to the nearest thousand.</summary>
    private static decimal OfferFor(ParcelDto parcel, Random rnd) =>
        Math.Round(parcel.Price * (0.90m + rnd.Next(0, 9) / 100m) / 1000m, MidpointRounding.AwayFromZero) * 1000m;

    // ---- Helpers ----

    /// <summary>Unwraps a successful service result, or stops the seed with the service's own message.</summary>
    private static T Need<T>(ServiceResult<T> result, string what) where T : class =>
        result.Ok && result.Value is not null
            ? result.Value
            : throw new SeedFailure($"{what}: {result.Message}");

    /// <summary>
    /// Populates realistic operational workflow items so Review, Alerts, Overdue aging, Service Cases,
    /// and Campaigns all show actionable Davao data immediately after seeding.
    /// </summary>
    private async Task SeedShowcaseExtrasAsync(
        IReadOnlyList<ParcelDto> parcels,
        IReadOnlyList<SeedContact> contacts,
        Staff seedAgent)
    {
        await using var db = dbFactory.Create(session.ConnectionString);
        var now = DateTime.UtcNow;

        // 1. Six interactions across open active leads for lead scoring and timeline richness.
        var openLeads = await db.Leads
            .Where(l => !l.CloseRequested && l.Stage != LeadStage.Closed && l.Stage != LeadStage.Lost)
            .OrderBy(l => l.CreatedAtUtc)
            .Take(6)
            .ToListAsync();
        InteractionChannel[] channels =
        [
            InteractionChannel.Call,
            InteractionChannel.Sms,
            InteractionChannel.Email,
            InteractionChannel.Viewing,
            InteractionChannel.Call,
            InteractionChannel.Sms
        ];
        for (var i = 0; i < openLeads.Count; i++)
        {
            var channel = channels[i % channels.Length];
            var direction = channel == InteractionChannel.Viewing
                ? InteractionDirection.NotApplicable
                : i % 2 == 0
                    ? InteractionDirection.CustomerToUs
                    : InteractionDirection.UsToCustomer;
            db.Interactions.Add(new Interaction
            {
                LeadId = openLeads[i].Id,
                Type = InteractionType.Inquiry,
                Channel = channel,
                Direction = direction,
                OccurredAtUtc = now.AddDays(-(6 - i)),
                Note = $"Davao site follow-up via {channel} regarding lot terms and availability.",
                LoggedByStaffId = seedAgent.Id
            });
        }

        // 2. Mark one confirmed Current deal Overdue so aging / SLA / alerts show live items.
        var dealLeadIdsWithDeals = await db.Deals.Select(d => d.LeadId).ToListAsync();
        var pendingCloseLead = await db.Leads
            .Include(l => l.Parcel)
            .Where(l => !l.CloseRequested
                && l.Stage != LeadStage.Lost
                && l.Stage != LeadStage.Closed
                && l.Parcel != null
                && l.Parcel.Status == ParcelStatus.Reserved
                && !dealLeadIdsWithDeals.Contains(l.Id))
            .OrderBy(l => l.CreatedAtUtc)
            .FirstOrDefaultAsync();

        var confirmedDeals = await db.Deals
            .Where(d => d.ConfirmedAtUtc != null && d.IsActive && d.Status == DealStatus.Current)
            .OrderBy(d => d.CreatedAtUtc)
            .Take(2)
            .ToListAsync();
        if (confirmedDeals.Count > 1)
        {
            confirmedDeals[1].Status = DealStatus.Overdue;
            confirmedDeals[1].ConfirmedAtUtc = now.AddDays(-95);
        }

        // 3. Tier B & C Service Cases and Campaigns.
        if (userSession.Tier is Tier.B or Tier.C)
        {
            var customerIds = contacts
                .Where(c => c.Type == ContactType.Customer)
                .Select(c => c.Id)
                .Take(6)
                .ToList();

            if (customerIds.Count > 0 && parcels.Count > 0)
            {
                (ServiceCaseKind Kind, ServiceCaseStatus Status, string Summary, int? Rating, string? Resolution)[] cases =
                [
                    (ServiceCaseKind.Inquiry, ServiceCaseStatus.Open, "Requested Davao lot title copy and vicinity map.", null, null),
                    (ServiceCaseKind.Inquiry, ServiceCaseStatus.Resolved, "Asked about Pag-IBIG and in-house amortization terms.", null, "Sent monthly amortization schedule and documentary checklist."),
                    (ServiceCaseKind.Complaint, ServiceCaseStatus.Open, "Slow response after weekend Davao site tripping.", null, null),
                    (ServiceCaseKind.Complaint, ServiceCaseStatus.Resolved, "Road drainage clearing requested near corner lot.", null, "Coordinated with engineering team; drainage cleared."),
                    (ServiceCaseKind.Feedback, ServiceCaseStatus.Resolved, "Clear explanation of Davao subdivision reservation fees.", 5, "Thanked buyer and logged positive feedback."),
                    (ServiceCaseKind.Feedback, ServiceCaseStatus.Open, "Helpful viewing experience with assigned Davao agent.", 4, null)
                ];

                for (var i = 0; i < cases.Length; i++)
                {
                    var spec = cases[i];
                    db.ServiceCases.Add(new ServiceCase
                    {
                        Kind = spec.Kind,
                        Status = spec.Status,
                        ContactId = customerIds[i % customerIds.Count],
                        ParcelId = parcels[i % parcels.Count].Id,
                        Channel = InteractionChannel.Call,
                        OccurredAtUtc = now.AddDays(-(10 - i)),
                        Summary = spec.Summary,
                        Details = $"{spec.Summary} (Davao showcase)",
                        Rating = spec.Rating,
                        RecordedByStaffId = seedAgent.Id,
                        AssignedToStaffId = seedAgent.Id,
                        SubjectStaffId = seedAgent.Id,
                        ResolutionNote = spec.Resolution,
                        ResolvedAtUtc = spec.Status == ServiceCaseStatus.Resolved ? now.AddDays(-2) : null,
                        ResolvedByStaffId = spec.Status == ServiceCaseStatus.Resolved ? seedAgent.Id : null
                    });
                }
            }

            var smsContacts = await db.Contacts
                .Where(c => c.ConsentSms && c.Phone != null)
                .OrderBy(c => c.FullName)
                .Take(5)
                .ToListAsync();

            var draftCampaign = new Campaign
            {
                Name = "Davao Year-End Spot DP Promo",
                ParcelId = parcels.Count > 0 ? parcels[0].Id : null,
                Offer = "5% discount on spot downpayment",
                ValidFromUtc = now.Date,
                ValidToUtc = now.Date.AddDays(30),
                Channel = CampaignChannel.Sms,
                Body = "WayPlot Davao: Enjoy 5% off spot downpayment on selected lots until month-end. Reply YES for site tripping.",
                AudienceFilterSet = true,
                Reason = "Re-engage open Davao inquiries before month-end cutoff.",
                Status = CampaignStatus.Draft,
                CreatedByStaffId = seedAgent.Id
            };
            var pendingCampaign = new Campaign
            {
                Name = "Davao Open House Weekend",
                ParcelId = parcels.Count > 1 ? parcels[1].Id : null,
                Offer = "Free site tripping & waived processing fee",
                ValidFromUtc = now.Date.AddDays(1),
                ValidToUtc = now.Date.AddDays(21),
                Channel = CampaignChannel.Sms,
                Body = "WayPlot Davao Open House this Saturday! Waived processing fee on reservations. Contact your agent to reserve a slot.",
                AudienceFilterSet = true,
                Reason = "Boost Saturday site visits for available Mindanao subdivision lots.",
                Status = CampaignStatus.PendingApproval,
                SubmittedAtUtc = now.AddHours(-6),
                SubmittedByStaffId = seedAgent.Id,
                CreatedByStaffId = seedAgent.Id
            };

            foreach (var campaign in new[] { draftCampaign, pendingCampaign })
            {
                db.Campaigns.Add(campaign);
                db.CampaignPromotions.Add(new CampaignPromotion
                {
                    CampaignId = campaign.Id,
                    Campaign = campaign,
                    Label = campaign.Offer
                });
                if (parcels.Count > 0)
                {
                    db.CampaignFilterParcels.Add(new CampaignFilterParcel
                    {
                        CampaignId = campaign.Id,
                        Campaign = campaign,
                        ParcelId = parcels[0].Id
                    });
                }
                foreach (var contact in smsContacts)
                {
                    db.CampaignAudienceMembers.Add(new CampaignAudienceMember
                    {
                        CampaignId = campaign.Id,
                        Campaign = campaign,
                        ContactId = contact.Id,
                        ConsentSmsAtSelection = contact.ConsentSms,
                        ConsentEmailAtSelection = contact.ConsentEmail,
                        SelectedAtUtc = now
                    });
                }
            }
        }

        await db.SaveChangesAsync();

        // 4. One pending Closed request and one pending GCash payment for the Admin Review queue.
        if (pendingCloseLead is not null)
        {
            await dealService.RequestClosedAsync(new CreateDealRequest(
                pendingCloseLead.Id,
                Price: null,
                ReservationFee: pendingCloseLead.Parcel?.ReservationFee ?? 20_000m));
        }

        if (confirmedDeals.Count > 0)
        {
            await dealService.RecordPaymentAsync(new RecordPaymentRequest(
                confirmedDeals[0].Id,
                25_000m,
                now.AddDays(-1),
                PaymentMethod.GCash,
                "DEMO-PENDING-GC-001"));
        }
    }

    private sealed record SeedContact(Guid Id, string FullName, string? Phone, ContactType Type);
    private sealed record ClosedDealSeedSummary(
        IReadOnlyList<ParcelDto> Parcels,
        IReadOnlyList<SeedContact> Contacts,
        int LeadCount,
        int DealCount,
        int CommissionCount,
        int PaymentCount);

    /// <summary>Internal flow control only. SeedAsync turns it into a RuleResult, so callers never see an exception.</summary>
    private sealed class SeedFailure(string message) : Exception(message);
}
