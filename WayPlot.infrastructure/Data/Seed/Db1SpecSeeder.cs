using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.domain.Services.Staff.MainTransaction;
using WayPlot.infrastructure.Tenancy;
using WayPlot.domain.Contracts.Staff.DealsPayments;
using WayPlot.domain.Contracts.Staff.MainTransaction;
using WayPlot.domain.Master;
using WayPlot.domain.Services.Staff.DealsPayments;

namespace WayPlot.infrastructure.Data.Seed;

/// <summary>Writes the DB1 dataset through the existing tenant services, using deterministic ids.</summary>
public sealed class Db1SpecSeeder(
    ITenantDbContextFactory dbFactory,
    TenantSession session,
    SessionContext userSession,
    IPipelineStageProvider pipelineStages,
    LeadService leadService,
    DealService dealService,
    CommissionService commissionService,
    InteractionService interactionService)
{
    private sealed class Db1SeedFailure(string message) : Exception(message);

    private static readonly string[] BuyerNames =
    [
        "Amelia Santos", "Bruno Reyes", "Carla Mendoza", "Dante Villanueva", "Elena Cruz",
        "Felipe Ramos", "Gina Delgado", "Hector Navarro", "Irene Bautista", "Jorge Castillo",
        "Karen Flores", "Luis Herrera", "Maya Ocampo", "Nico Salazar", "Olivia Tan",
        "Paolo Gonzales", "Quinn Mercado", "Rafael Aquino", "Sofia Estrella", "Tomas Rivera",
        "Ursula Lim", "Victor Reyes", "Wendy Chan", "Xander Dy", "Yasmine Co",
        "Zachary Tan", "Rosario Dela Cruz", "Eduardo Villanueva", "Leonor Mayes", "Teodoro Ramos"
    ];

    private static readonly string[] Descriptions =
    [
        "Corner lot beside the clubhouse",
        "Interior lot with mature trees",
        "Elevated lot near the main road",
        "Wide frontage facing the park"
    ];

    public async Task<RuleResult> SeedAsync(Db1TenantSeedSpec spec, CancellationToken ct = default)
    {
        if (!session.IsStarted)
            return RuleResult.Fail("Sign in first. The DB1 seeder needs an open tenant database.");
        if (userSession.Role != "TenantAdmin" || !userSession.UserId.HasValue)
            return RuleResult.Fail("The DB1 seeder must run as a Tenant Admin.");

        try
        {
            await pipelineStages.EnsureLoadedAsync();
            await EnsureCommissionRulesAsync();

            await using (var db = dbFactory.Create(session.ConnectionString))
            {
                if (await db.Parcels.IgnoreQueryFilters().AnyAsync(ct))
                    return RuleResult.Fail($"{spec.DatabaseName} already has parcels. Reset the database first.");
                await InsertFixedParentsAsync(db, spec, ct);
            }

            var leadIds = await ReadLeadIdsAsync(spec, ct);
            await MoveLeadsAsync(leadIds, ct);
            await LogInteractionsAsync(leadIds, ct);
            await CreateDealsAsync(spec, leadIds, ct);

            return RuleResult.Success(
                $"{spec.DatabaseName}: 3 owners, 12 parcels, 30 contacts, 30 leads, 6 deals, commission rules, referral bonus and interactions created from the DB1 spec.");
        }
        catch (Db1SeedFailure ex)
        {
            return RuleResult.Fail(ex.Message);
        }
        catch (Exception ex) when (ex is SqlException or DbUpdateException)
        {
            return RuleResult.Fail("The DB1 seed could not be saved. The database refused a write.");
        }
    }

    private async Task EnsureCommissionRulesAsync()
    {
        var current = Need(await commissionService.GetRulesAsync(), "Read commission rules");
        var expectedVersion = current.Current?.Version ?? 0;
        Need(await commissionService.SaveRulesAsync(new CommissionRulesRequest(
            CommissionCalculationType.Percent,
            5m,
            70m,
            30m,
            0m,
            CommissionCalculationType.Fixed,
            1000m,
            CommissionPayableTiming.OnConfirmation,
            expectedVersion)), "Save DB1 commission rules");
    }

    private async Task InsertFixedParentsAsync(TenantDbContext db, Db1TenantSeedSpec spec, CancellationToken ct)
    {
        var admin = await db.Staffs.IgnoreQueryFilters()
            .SingleOrDefaultAsync(p => p.Username == spec.AdminUsernames[0], ct)
            ?? throw new Db1SeedFailure($"Missing staff row for {spec.AdminUsernames[0]}.");
        var agentOne = await db.Staffs.IgnoreQueryFilters()
            .SingleOrDefaultAsync(p => p.Username == spec.AgentUsernames[0], ct)
            ?? throw new Db1SeedFailure($"Missing staff row for {spec.AgentUsernames[0]}.");
        _ = await db.Staffs.IgnoreQueryFilters()
            .SingleOrDefaultAsync(p => p.Username == spec.AgentUsernames[1], ct)
            ?? throw new Db1SeedFailure($"Missing staff row for {spec.AgentUsernames[1]}.");
        _ = admin;

        var owners = new List<Owner>();
        for (var i = 0; i < 3; i++)
        {
            owners.Add(new Owner
            {
                Id = Db1SeedSpec.Id(spec.Key, "Owner", i + 1),
                Name = i switch
                {
                    0 => spec.CompanyName,
                    1 => "Rosario Dela Cruz",
                    _ => "Eduardo Villanueva"
                },
                Phone = i switch
                {
                    0 => "09175550100",
                    1 => "09175550141",
                    _ => "09285550172"
                },
                Email = i == 0 ? null : $"db1.{spec.Key.ToLowerInvariant()}.owner{i + 1}@example.com",
                ListingAgreementOnFile = i != 0
            });
        }
        db.Owners.AddRange(owners);

        var waterUtility = new Utility { Id = Db1SeedSpec.Id(spec.Key, "Utility", 1), Name = "Water" };
        var powerUtility = new Utility { Id = Db1SeedSpec.Id(spec.Key, "Utility", 2), Name = "Power" };
        db.Utilities.AddRange(waterUtility, powerUtility);

        var parcels = new List<Parcel>();
        for (var i = 0; i < 12; i++)
        {
            var column = i % 4;
            var row = i / 4;
            var area = 250m + (i % 7) * 25m;
            var perSqm = 9000m + (i % 5) * 500m;
            var price = Math.Round(area * perSqm / 1000m, 0, MidpointRounding.AwayFromZero) * 1000m;
            var parcel = new Parcel
            {
                Id = Db1SeedSpec.Id(spec.Key, "Parcel", i + 1),
                Label = $"Blk {row + 1} Lot {column + 1}",
                Description = Descriptions[i % Descriptions.Length],
                AreaSqm = area,
                Zoning = i % 2 == 0 ? "R-1" : "R-2",
                Price = price,
                ReservationFee = 20_000m,
                Status = ParcelStatus.Available,
                GeoJson = Polygon(spec, i, column, row),
                TaxDeclarationNo = $"TD-DB1-{spec.Key}-{1000 + i:D4}",
                TitleNo = $"TCT-DB1-{spec.Key}-{210000 + i * 331}",
                RoadAccess = "Barangay road, 5 m wide",
                OwnerId = owners[i % owners.Count].Id,
                AssignedStaffId = agentOne.Id
            };
            parcels.Add(parcel);
            db.ParcelUtilities.Add(new ParcelUtility
            {
                Id = Db1SeedSpec.Id(spec.Key, "ParcelUtilityWater", i + 1),
                ParcelId = parcel.Id,
                UtilityId = waterUtility.Id
            });
            db.ParcelUtilities.Add(new ParcelUtility
            {
                Id = Db1SeedSpec.Id(spec.Key, "ParcelUtilityPower", i + 1),
                ParcelId = parcel.Id,
                UtilityId = powerUtility.Id
            });
        }
        db.Parcels.AddRange(parcels);

        var contacts = new List<Contact>();
        for (var i = 0; i < 30; i++)
        {
            var landowner = i is >= 26 and <= 29;
            var prefix = landowner ? "0928" : "0917";
            var mobile = $"{prefix}{1000000 + i * 137:D7}";
            contacts.Add(new Contact
            {
                Id = Db1SeedSpec.Id(spec.Key, "Contact", i + 1),
                FullName = BuyerNames[i],
                Phone = $"{mobile[..4]} {mobile.Substring(4, 3)} {mobile[7..]}",
                PhoneNormalized = mobile,
                Email = $"db1.{spec.Key.ToLowerInvariant()}.contact.{i + 1:000}@example.com",
                Source = (LeadSource)(i % 6),
                Type = landowner ? ContactType.Landowner : i % 7 == 0 ? ContactType.Client : ContactType.Customer,
                ConsentSms = i % 4 < 2,
                ConsentEmail = i % 3 != 1,
                ConsentAtUtc = Db1SeedSpec.SeedDateUtc,
                AssignedStaffId = agentOne.Id
            });
        }
        db.Contacts.AddRange(contacts);
        db.ContactReferrals.Add(new ContactReferral
        {
            Id = Db1SeedSpec.Id(spec.Key, "ContactReferral", 1),
            ContactId = contacts[0].Id,
            Kind = ReferrerKind.Contact,
            ReferrerContactId = contacts[1].Id
        });
        // The first confirmed deal uses contact 20; give it a referrer so the referral bonus is generated.
        db.ContactReferrals.Add(new ContactReferral
        {
            Id = Db1SeedSpec.Id(spec.Key, "ContactReferral", 2),
            ContactId = contacts[20].Id,
            Kind = ReferrerKind.Contact,
            ReferrerContactId = contacts[1].Id
        });

        var stagePlan = BuildStagePlan();
        for (var i = 0; i < stagePlan.Count; i++)
        {
            db.Leads.Add(new Lead
            {
                Id = Db1SeedSpec.Id(spec.Key, "Lead", i + 1),
                ContactId = contacts[i % 26].Id,
                ParcelId = parcels[stagePlan[i]].Id,
                Stage = LeadStage.New,
                AssignedStaffId = agentOne.Id,
                LastActivityAtUtc = Db1SeedSpec.SeedDateUtc.AddSeconds(i)
            });
        }

        await db.SaveChangesAsync(ct);
    }

    private static List<int> BuildStagePlan()
    {
        var plan = new List<int>();
        plan.AddRange(new[] { 0, 1, 2, 3, 4 });
        plan.AddRange(new[] { 5, 6, 7, 8, 9 });
        plan.AddRange(new[] { 10, 11, 0, 1, 2 });
        plan.AddRange(new[] { 3, 4, 5, 6, 7 });
        plan.AddRange(new[] { 8, 9, 10, 11, 0 });
        plan.AddRange(new[] { 1, 2, 3, 4, 5 });
        return plan;
    }

    private static string Polygon(Db1TenantSeedSpec spec, int index, int column, int row)
    {
        var (centerLat, centerLon, _) = TenantSeeder.LocationForDatabase(spec.DatabaseName);
        var x = -60 + column * 30;
        var y = -50 + row * 34;
        var width = 18 + index % 4;
        var height = 14 + index % 3;
        return TenantSeeder.BuildPolygonGeoJson(centerLat, centerLon, x, y, width, height);
    }

    private async Task<Dictionary<LeadStage, List<Guid>>> ReadLeadIdsAsync(
        Db1TenantSeedSpec spec,
        CancellationToken ct)
    {
        await using var db = dbFactory.Create(session.ConnectionString);
        var leads = await db.Leads.AsNoTracking().IgnoreQueryFilters()
            .OrderBy(l => l.LastActivityAtUtc)
            .ToListAsync(ct);
        if (leads.Count != 30)
            throw new Db1SeedFailure($"{spec.DatabaseName}: expected 30 seeded leads, found {leads.Count}.");

        var result = Db1SeedSpec.ActiveLeadStages.ToDictionary(stage => stage, _ => new List<Guid>());
        for (var i = 0; i < 30; i++)
            result[Db1SeedSpec.ActiveLeadStages[i / 5]].Add(leads[i].Id);
        return result;
    }

    private async Task MoveLeadsAsync(Dictionary<LeadStage, List<Guid>> leadIds, CancellationToken ct)
    {
        var activeStages = ActiveStages();
        foreach (var target in new[] { LeadStage.Contacted, LeadStage.Viewing, LeadStage.Negotiation })
        {
            var position = activeStages.IndexOf(target);
            if (position < 0)
                continue;

            foreach (var id in leadIds[target])
                await AdvanceAsync(id, activeStages, position + 1);
        }

        foreach (var id in leadIds[LeadStage.Lost])
        {
            if (activeStages.Count > 0 && activeStages[0] != LeadStage.Negotiation)
                await AdvanceAsync(id, activeStages, 1);
            Need(await leadService.MoveStageAsync(new MoveStageRequest(
                    id, LeadStage.Lost, "DB1 seed: lost to another lot.", "Bought another lot")),
                $"Move lead {id} to Lost");
        }

        _ = ct;
    }

    private List<LeadStage> ActiveStages() => pipelineStages.GetConfiguration()
        .Where(stage => stage.IsActive)
        .OrderBy(stage => stage.SortOrder)
        .Select(stage => stage.Stage)
        .ToList();

    private async Task AdvanceAsync(Guid leadId, List<LeadStage> stages, int count)
    {
        for (var i = 0; i < count && i < stages.Count; i++)
        {
            var stage = stages[i];
            Need(await leadService.MoveStageAsync(new MoveStageRequest(leadId, stage, $"DB1 seed: {stage}.")),
                $"Move lead {leadId} to {stage}");
        }
    }

    private async Task LogInteractionsAsync(Dictionary<LeadStage, List<Guid>> leadIds, CancellationToken ct)
    {
        var openLeads = Db1SeedSpec.ActiveLeadStages
            .Where(stage => stage is not (LeadStage.Closed or LeadStage.Lost))
            .SelectMany(stage => leadIds[stage])
            .Take(6)
            .ToList();

        for (var i = 0; i < openLeads.Count; i++)
        {
            Need(await interactionService.LogAsync(new LogInteractionRequest(
                    openLeads[i],
                    "Call",
                    InteractionChannel.Call,
                    Db1SeedSpec.SeedDateUtc.AddMinutes(-60 + i * 2),
                    $"DB1 seed call {i + 1}: confirmed the lot and price.",
                    null)),
                $"Log call for lead {openLeads[i]}");
            Need(await interactionService.LogAsync(new LogInteractionRequest(
                    openLeads[i],
                    "Email",
                    InteractionChannel.Email,
                    Db1SeedSpec.SeedDateUtc.AddMinutes(-59 + i * 2),
                    $"DB1 seed email {i + 1}: sent the reservation terms.",
                    null)),
                $"Log email for lead {openLeads[i]}");
        }

        _ = ct;
    }

    private async Task CreateDealsAsync(
        Db1TenantSeedSpec spec,
        Dictionary<LeadStage, List<Guid>> leadIds,
        CancellationToken ct)
    {
        var activeStages = ActiveStages();
        foreach (var id in leadIds[LeadStage.Closed])
            await AdvanceAsync(id, activeStages, activeStages.Count);

        var pendingLead = leadIds[LeadStage.Negotiation][4];
        var discounts = new[] { 0m, 25000m, 50000m, 0m, 100000m, 75000m };
        var downPayments = new[] { 100000m, 150000m, 200000m, 250000m, 120000m, 140000m };

        for (var i = 0; i < 6; i++)
        {
            var leadId = i == 0 ? pendingLead : leadIds[LeadStage.Closed][i - 1];
            var dealId = Db1SeedSpec.Id(spec.Key, "Deal", i + 1);
            await InsertUnconfirmedDealAsync(dealId, leadId, downPayments[i], discounts[i], ct);
            if (i == 0)
                continue;

            Need(await dealService.ConfirmClosedAsync(dealId, ParcelStatus.Sold), $"Confirm DB1 deal {i}");
            await NormalizePayoutIdsAsync(dealId, spec.Key, i, ct);
            await AddPaymentAsync(spec, dealId, i, downPayments[i], ct);
            await SetCommissionStatusesAsync(dealId, i, ct);

            if (i == 2)
                await MarkOverdueAsync(dealId, ct);
            if (i == 4)
            {
                Need(await dealService.CancelDealAsync(dealId, "DB1 seed: cancelled deal.", DealMoneyOutcome.Kept, null),
                    $"Cancel DB1 deal {i}");
            }
            if (i == 5)
            {
                Need(await dealService.DefaultDealAsync(dealId, "DB1 seed: defaulted deal.", DealMoneyOutcome.Kept, null),
                    $"Default DB1 deal {i}");
            }
        }
    }

    private async Task InsertUnconfirmedDealAsync(
        Guid dealId,
        Guid leadId,
        decimal downPayment,
        decimal discount,
        CancellationToken ct)
    {
        await using var db = dbFactory.Create(session.ConnectionString);
        var lead = await db.Leads.IgnoreQueryFilters().SingleAsync(l => l.Id == leadId, ct)
                   ?? throw new Db1SeedFailure("DB1 lead disappeared before deal creation.");
        var parcel = await db.Parcels.IgnoreQueryFilters().SingleAsync(p => p.Id == lead.ParcelId, ct)
                     ?? throw new Db1SeedFailure("DB1 parcel disappeared before deal creation.");
        var net = parcel.Price - discount;

        lead.CloseRequested = true;
        parcel.Status = ParcelStatus.Reserved;
        db.Deals.Add(new Deal
        {
            Id = dealId,
            LeadId = leadId,
            ParcelId = parcel.Id,
            ContactId = lead.ContactId,
            AgentStaffId = lead.AssignedStaffId ?? userSession.UserId!.Value,
            Price = parcel.Price,
            Discount = discount,
            ReservationFee = parcel.ReservationFee,
            DownPayment = downPayment,
            IsInstallment = true,
            InstallmentCount = 6,
            InstallmentAmount = decimal.Round((net - downPayment) / 6m, 2, MidpointRounding.AwayFromZero),
            DueDay = 15,
            LatePenaltyPercentPerMonth = 0m,
            Status = DealStatus.Current,
            IsActive = true
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task AddPaymentAsync(
        Db1TenantSeedSpec spec,
        Guid dealId,
        int dealIndex,
        decimal downPayment,
        CancellationToken ct)
    {
        var receipt = $"DB1-{dealIndex:000}-{Db1SeedSpec.SeedDateUtc:yyyyMMdd}";
        var amount = dealIndex != 3 ? downPayment : await ReadNetPriceAsync(dealId, ct);
        var recorded = await dealService.RecordPaymentAsync(new RecordPaymentRequest(
            dealId,
            amount,
            Db1SeedSpec.SeedDateUtc.AddDays(-80),
            PaymentMethod.BankTransfer,
            receipt));
        var payment = Need(recorded, $"Record DB1 payment for deal {dealIndex}");

        // ConfirmPaymentAsync refuses an Overdue deal; MarkOverdueAsync records the confirmed state directly.
        if (dealIndex != 2)
            Need(await dealService.ConfirmPaymentAsync(payment.Id), $"Confirm DB1 payment for deal {dealIndex}");

        await ExecuteAsync(
            "UPDATE Payments SET Id = @id WHERE ReceiptNo = @receipt",
            ct,
            ("@id", Db1SeedSpec.Id(spec.Key, "Payment", dealIndex)),
            ("@receipt", receipt));
    }

    private async Task<decimal> ReadNetPriceAsync(Guid dealId, CancellationToken ct)
    {
        await using var db = dbFactory.Create(session.ConnectionString);
        var deal = await db.Deals.AsNoTracking().IgnoreQueryFilters().SingleAsync(d => d.Id == dealId, ct);
        return decimal.Round(deal.Price - deal.Discount, 2);
    }

    private async Task NormalizePayoutIdsAsync(Guid dealId, string tenantKey, int dealIndex, CancellationToken ct)
    {
        List<Guid> payoutIds;
        await using (var db = dbFactory.Create(session.ConnectionString))
        {
            var payouts = await db.Commissions.AsNoTracking().IgnoreQueryFilters()
                .Include(p => p.RecipientStaff)
                .Where(p => p.DealId == dealId)
                .ToListAsync(ct);
            payoutIds = payouts
                .OrderBy(p => p.RecipientKind == CommissionRecipientKind.Company
                    ? "Company"
                    : p.RecipientStaff?.Role ?? Roles.Agent, StringComparer.OrdinalIgnoreCase)
                .Select(p => p.Id)
                .ToList();
        }

        var index = 0;
        foreach (var oldId in payoutIds)
        {
            index++;
            var newId = Db1SeedSpec.Id(tenantKey, "Commission", dealIndex * 10 + index);
            await ExecuteAsync("UPDATE Commissions SET Id = @new WHERE Id = @old", ct,
                ("@new", newId), ("@old", oldId));
        }

        var bonusId = Db1SeedSpec.Id(tenantKey, "ReferralBonus", dealIndex);
        await ExecuteAsync(
            "UPDATE ReferralBonuses SET Id = @id WHERE DealId = @dealId AND Id <> @id",
            ct,
            ("@id", bonusId),
            ("@dealId", dealId));
    }

    private async Task SetCommissionStatusesAsync(Guid dealId, int dealIndex, CancellationToken ct)
    {
        await using var db = dbFactory.Create(session.ConnectionString);
        var payouts = await db.Commissions.AsNoTracking().IgnoreQueryFilters()
            .Include(p => p.RecipientStaff)
            .Where(p => p.DealId == dealId)
            .ToListAsync(ct);

        foreach (var payout in payouts)
        {
            var isAgent = payout.RecipientKind == CommissionRecipientKind.Staff
                && string.Equals(payout.RecipientStaff?.Role ?? Roles.Agent, Roles.Agent, StringComparison.OrdinalIgnoreCase);
            var target = dealIndex switch
            {
                2 => isAgent ? CommissionStatus.Approved : CommissionStatus.Paid,
                3 => CommissionStatus.Paid,
                _ => CommissionStatus.Pending
            };
            if (target == CommissionStatus.Pending)
                continue;

            Need(await commissionService.ApproveAsync(PayoutKind.Commission, payout.Id), $"Approve commission {payout.Id}");
            if (target == CommissionStatus.Paid)
                Need(await commissionService.MarkPaidAsync(PayoutKind.Commission, payout.Id), $"Mark commission {payout.Id} paid");
        }
    }

    private async Task MarkOverdueAsync(Guid dealId, CancellationToken ct)
    {
        await ExecuteAsync(
            "UPDATE Deals SET Status = @status, ConfirmedAtUtc = @confirmed WHERE Id = @id",
            ct,
            ("@status", DealStatus.Overdue.ToString()),
            ("@confirmed", Db1SeedSpec.SeedDateUtc.AddDays(-90)),
            ("@id", dealId));
        await ExecuteAsync(
            "UPDATE Payments SET Status = @status, ConfirmedAtUtc = @confirmed WHERE DealId = @id",
            ct,
            ("@status", PaymentStatus.Confirmed.ToString()),
            ("@confirmed", Db1SeedSpec.SeedDateUtc.AddDays(-79)),
            ("@id", dealId));
    }

    private async Task ExecuteAsync(string sql, CancellationToken ct, params (string Name, object Value)[] parameters)
    {
        await using var db = dbFactory.Create(session.ConnectionString);
        await db.Database.ExecuteSqlRawAsync(
            sql,
            parameters.Select(p => (object)new SqlParameter(p.Name, p.Value)).ToArray(),
            ct);
    }

    private static T Need<T>(ServiceResult<T> result, string action)
    {
        if (!result.Ok || result.Value is null)
            throw new Db1SeedFailure($"{action}: {result.Message}");
        return result.Value;
    }

    private static void Need(RuleResult result, string action)
    {
        if (!result.Ok)
            throw new Db1SeedFailure($"{action}: {result.Message}");
    }
}
