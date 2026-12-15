using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.BusinessIntelligence;
using WayPlot.domain.Services.Staff.DataCollection;
using WayPlot.UI.Controls;
using WayPlot.Views.Shared.BusinessIntelligence;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// Tier B business intelligence. The calculator is pure, so these tests fix the clock and feed
/// the records directly; no database and no screen is involved.
/// </summary>
public sealed class BiTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid AgentA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AgentB = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly BiStage[] Stages =
    [
        new(LeadStage.New, "New", 0),
        new(LeadStage.Contacted, "Contacted", 1),
        new(LeadStage.Viewing, "Viewing", 2),
        new(LeadStage.Negotiation, "Negotiation", 3),
        new(LeadStage.Closed, "Closed", 4),
        new(LeadStage.Lost, "Lost", 5)
    ];

    [Fact]
    public void Pipeline_and_pending_kpis_use_the_right_rows()
    {
        var source = Source();

        var snapshot = BiCalculator.Build(source, BiFilter.Default, Now);

        Assert.Equal("₱1,000,000.00", Kpi(snapshot, "pipeline").Value);
        Assert.Equal("1 active deals", Kpi(snapshot, "pipeline").Note);
        Assert.Equal("₱110,000.00", Kpi(snapshot, "pending-commissions").Value);
        Assert.Equal("3 payouts pending", Kpi(snapshot, "pending-commissions").Note);
        Assert.Equal("1", Kpi(snapshot, "open-leads").Value);
    }

    [Fact]
    public void Drilldown_rows_carry_the_record_that_opens_them()
    {
        var source = Source();

        var snapshot = BiCalculator.Build(source, BiFilter.Default, Now);

        var pipeline = snapshot.Find("pipeline")!;
        Assert.NotEmpty(pipeline.Rows);
        Assert.All(pipeline.Rows, row =>
        {
            Assert.Equal(BiRecordKind.Deal, row.RecordKind);
            Assert.Contains(row.RecordId, source.Deals.Select(deal => (Guid?)deal.Id));
        });

        var openLeads = snapshot.Find("open-leads")!;
        Assert.NotEmpty(openLeads.Rows);
        Assert.All(openLeads.Rows, row => Assert.Equal(BiRecordKind.Lead, row.RecordKind));

        // A payout row has no single screen of its own, so it must not pretend to open one.
        Assert.All(snapshot.Find("pending-commissions")!.Rows, row => Assert.False(row.HasRecord));
    }

    [Fact]
    public void Drilldown_row_click_hands_back_its_record_and_ignores_rows_without_one()
    {
        var dealId = Guid.NewGuid();
        var withRecord = new BiDrillRow(
            ["Bago Lot 12", "₱1.00"], RecordKind: BiRecordKind.Deal, RecordId: dealId);
        var withoutRecord = new BiDrillRow(["Referral bonus", "₱1.00"]);
        var drilldown = new BiDrilldown(
            "pipeline", "Pipeline deals", "Open deals.", [new BiColumn("Client", false)],
            [withRecord, withoutRecord]);

        using var dialog = new BiDrilldownDialog();
        dialog.LoadDrilldown(
            drilldown,
            row => row.HasRecord,
            row => $"Analysis for {row.Cells[0]}");

        // Single-clicking a row stays in the dialog and updates the analysis box without redirecting.
        var grid = Descendants(dialog).OfType<DataGridView>().Single();
        typeof(DataGridView)
            .GetMethod("OnCellClick", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(grid, [new DataGridViewCellEventArgs(0, 0)]);
        Assert.Null(dialog.RequestedRecord);
        var analysisBox = Descendants(dialog).OfType<TextBox>().Single();
        Assert.Equal("Analysis for Bago Lot 12", analysisBox.Text);

        // Opening explicitly (double-click / Enter) hands back only rows that carry a record.
        OpenRow(dialog, 1);
        Assert.Null(dialog.RequestedRecord);

        OpenRow(dialog, 0);
        Assert.Same(withRecord, dialog.RequestedRecord);

        var caseRow = new BiDrillRow(["Customer", "Complaint"], DetailText: "Resolution summary: Called back.");
        using var caseDialog = new BiDrilldownDialog();
        caseDialog.LoadDrilldown(
            new BiDrilldown("service-cases", "Customer satisfaction", "Cases.",
                [new BiColumn("Contact", false), new BiColumn("Kind", false)], [caseRow]),
            _ => false);
        typeof(BiDrilldownDialog)
            .GetMethod("ShowRowDetails", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(caseDialog, [0]);
        var details = Descendants(caseDialog).OfType<TextBox>().Single();
        Assert.Equal("Resolution summary: Called back.", details.Text);

        static void OpenRow(BiDrilldownDialog target, int index) =>
            typeof(BiDrilldownDialog)
                .GetMethod("OpenRow", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(target, [index]);
    }

    [Fact]
    public void Pending_payouts_count_approved_rows_until_they_are_paid()
    {
        var source = Source();
        var approved = new Commission
        {
            Deal = source.Deals[0], RecipientKind = CommissionRecipientKind.Staff, RecipientStaffId = AgentA,
            Amount = 25_000m, Status = CommissionStatus.Approved
        };
        var approvedBonus = new ReferralBonus
        {
            Deal = source.Deals[0], ReferrerName = "Referral", Amount = 5_000m,
            Status = CommissionStatus.Approved
        };
        var paidAfterApproval = new Commission
        {
            Deal = source.Deals[0], RecipientKind = CommissionRecipientKind.Staff, RecipientStaffId = AgentA,
            Amount = 40_000m, Status = CommissionStatus.Paid, PaidAtUtc = Now.AddDays(-1)
        };
        var withApproved = source with
        {
            Commissions = [.. source.Commissions, approved, paidAfterApproval],
            ReferralBonuses = [.. source.ReferralBonuses, approvedBonus]
        };

        var snapshot = BiCalculator.Build(withApproved, BiFilter.Default, Now);

        // 50,000 + 50,000 + 10,000 pending, plus 25,000 + 5,000 approved. The Paid row stays out.
        Assert.Equal("₱140,000.00", Kpi(snapshot, "pending-commissions").Value);
        Assert.Equal("5 payouts pending", Kpi(snapshot, "pending-commissions").Note);

        var table = Assert.IsType<BiDrilldown>(snapshot.Find("pending-commissions"));
        Assert.Equal(5, table.Rows.Count);
        Assert.Contains(table.Rows, row => row.Cells[3] == "Approved");
        Assert.DoesNotContain(table.Rows, row => row.Cells[3] == "Paid");
        Assert.Equal("₱140,000.00", table.TotalValue);
    }

    [Fact]
    public void Collections_only_counts_confirmed_payments_inside_the_period()
    {
        var source = Source();

        var snapshot = BiCalculator.Build(source, BiFilter.Default, Now);

        Assert.Equal("₱300,000.00", Kpi(snapshot, "collections").Value);
        Assert.Equal("1 confirmed payments", Kpi(snapshot, "collections").Note);
        var table = Assert.IsType<BiDrilldown>(snapshot.Find("collections"));
        var row = Assert.Single(table.Rows);
        Assert.Contains("DEMO-001", row.Cells);
        Assert.Equal("₱300,000.00", row.Cells[^1]);
    }

    [Fact]
    public void Funnel_and_status_charts_map_every_row_to_its_category()
    {
        var snapshot = BiCalculator.Build(Source(), BiFilter.Default, Now);

        var funnel = Assert.IsType<BiChart>(snapshot.Charts.Single(chart => chart.Key == "funnel"));
        Assert.Equal(5, funnel.Categories.Count);
        var contacted = funnel.Categories.Select((name, index) => (name, index))
            .Single(item => item.name == "Contacted").index;
        Assert.Equal(1m, funnel.Series[0].Values[contacted]);

        var status = Assert.IsType<BiDrilldown>(snapshot.Find("deals-status"));
        var cancelled = status.Rows.Single(row => row.Cells[3] == "Cancelled");
        Assert.Equal(3, cancelled.CategoryIndex);   // Current, Overdue, FullyPaid, Cancelled
        Assert.Equal(1, status.Rows.Count(row => row.CategoryIndex == 3));
    }

    [Fact]
    public void Agent_filter_narrows_deals_leads_and_pending_payouts()
    {
        var snapshot = BiCalculator.Build(Source(), new BiFilter(BiPeriod.Last90Days, AgentB), Now);

        Assert.Equal("₱0.00", Kpi(snapshot, "pipeline").Value);
        Assert.Equal("0", Kpi(snapshot, "open-leads").Value);
        Assert.Equal("₱50,000.00", Kpi(snapshot, "pending-commissions").Value);
        // A single-agent filter has nobody to rank, so the Top agents chart is not produced at all.
        Assert.DoesNotContain(snapshot.Charts, chart => chart.Key == "agents");
        Assert.Equal("₱2,000,000.00", Kpi(snapshot, "closed").Value);
    }

    [Fact]
    public void Service_case_chart_counts_kinds_and_statuses_and_drills_into_case_details()
    {
        var source = Source() with
        {
            ServiceCases =
            [
                Case(ServiceCaseKind.Inquiry, ServiceCaseStatus.Open, "Buyer", AgentA),
                Case(ServiceCaseKind.Complaint, ServiceCaseStatus.Resolved, "Owner", AgentA,
                    details: "The parcel update was late.", resolution: "The owner was called."),
                Case(ServiceCaseKind.Feedback, ServiceCaseStatus.Resolved, "Client", AgentA, rating: 4)
            ]
        };

        var snapshot = BiCalculator.Build(source, BiFilter.Default, Now);
        var chart = Assert.IsType<BiChart>(snapshot.Charts.Single(item => item.Key == "service-cases"));

        Assert.Equal(["Inquiry", "Complaint", "Feedback"], chart.Categories);
        Assert.Equal([1m, 0m, 0m], chart.Series[0].Values);
        Assert.Equal([0m, 1m, 1m], chart.Series[2].Values);
        Assert.Contains("50% of inquiries and complaints resolved", chart.Subtitle);
        Assert.Contains("average feedback rating 4/5", chart.Subtitle);

        var table = Assert.IsType<BiDrilldown>(snapshot.Find("service-cases"));
        // The case table leads with Logged by and the five W columns; Kind sits at index 3.
        var complaint = table.Rows.Single(row => row.Cells[3] == "Complaint");
        Assert.Contains("The parcel update was late.", complaint.DetailText);
        Assert.Contains("The owner was called.", complaint.DetailText);

        var agentSnapshot = BiCalculator.Build(
            source, new BiFilter(BiPeriod.Last90Days, AgentB), Now);
        Assert.All(agentSnapshot.Charts.Single(item => item.Key == "service-cases").Series,
            series => Assert.All(series.Values, value => Assert.Equal(0m, value)));
    }

    [Fact]
    public void Branch_manager_case_drilldown_redacts_details_and_resolution_notes()
    {
        var source = Source() with
        {
            ServiceCases =
            [
                Case(ServiceCaseKind.Complaint, ServiceCaseStatus.Resolved, "Owner", AgentA,
                    details: "Private complaint details.", resolution: "Private resolution.")
            ],
            RedactCaseDetails = true
        };

        var snapshot = BiCalculator.Build(source, BiFilter.Default, Now);
        var row = Assert.Single(snapshot.Find("service-cases")!.Rows);

        Assert.Contains("Summary:", row.DetailText);
        Assert.DoesNotContain("Private complaint details.", row.DetailText);
        Assert.DoesNotContain("Private resolution.", row.DetailText);
    }

    [Fact]
    public void Ninety_day_trend_has_six_buckets_and_period_rows()
    {
        var snapshot = BiCalculator.Build(Source(), BiFilter.Default, Now);

        var trend = Assert.IsType<BiChart>(snapshot.Charts.Single(chart => chart.Key == "trend"));
        Assert.Equal(6, trend.Categories.Count);
        Assert.Equal(2, trend.Series.Count);
        Assert.Equal(300_000m, trend.Series[0].Values[^1]);

        var table = Assert.IsType<BiDrilldown>(snapshot.Find("trend"));
        var row = Assert.Single(table.Rows);
        Assert.Equal(5, row.CategoryIndex);
    }

    [Fact]
    public void All_time_trend_starts_at_the_oldest_record_and_uses_quarterly_buckets()
    {
        var old = new Deal
        {
            Lead = new Lead
            {
                Contact = new Contact { FullName = "Old Buyer" },
                Parcel = new Parcel { Label = "Old Lot" },
                Stage = LeadStage.Closed,
                CreatedAtUtc = new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc)
            },
            AgentStaffId = AgentA,
            Price = 500_000m,
            Status = DealStatus.FullyPaid,
            IsActive = false,
            CreatedAtUtc = new DateTime(2024, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            ConfirmedAtUtc = new DateTime(2024, 1, 20, 0, 0, 0, DateTimeKind.Utc)
        };
        old.Payments.Add(new Payment
        {
            Deal = old,
            Amount = 500_000m,
            Status = PaymentStatus.Confirmed,
            PaidAtUtc = new DateTime(2024, 1, 20, 0, 0, 0, DateTimeKind.Utc),
            ReceiptNo = "OLD-001",
            Method = PaymentMethod.Cash
        });
        var staff = new List<Staff>
        {
            new() { Id = AgentA, FullName = "Ana Cruz", Role = Roles.Agent, IsActive = true }
        };

        var snapshot = BiCalculator.Build(
            new BiSource([old], [], [], [], staff, Stages),
            new BiFilter(BiPeriod.AllTime, null),
            Now);

        var trend = Assert.IsType<BiChart>(snapshot.Charts.Single(chart => chart.Key == "trend"));
        // January 2024 to November 2026 is 35 months, so the axis switches to calendar quarters.
        Assert.Equal(12, trend.Categories.Count);
        Assert.Equal("Q1 2024", trend.Categories[0]);
        Assert.Equal("Q4 2026", trend.Categories[^1]);
        Assert.Equal(500_000m, trend.Series[0].Values.Sum());
    }

    [Fact]
    public void All_time_trend_uses_monthly_buckets_for_a_short_history()
    {
        var recentLead = new Lead
        {
            Contact = new Contact { FullName = "New Buyer" },
            Parcel = new Parcel { Label = "New Lot" },
            AssignedStaffId = AgentA,
            Stage = LeadStage.New,
            CreatedAtUtc = Now.AddMonths(-6)
        };

        var snapshot = BiCalculator.Build(
            new BiSource([], [recentLead], [], [], [], Stages),
            new BiFilter(BiPeriod.AllTime, null),
            Now);

        var trend = Assert.IsType<BiChart>(snapshot.Charts.Single(chart => chart.Key == "trend"));
        Assert.Equal(7, trend.Categories.Count);
        Assert.Equal("May 26", trend.Categories[0]);
        Assert.Equal("Nov 26", trend.Categories[^1]);
    }

    [Fact]
    public void Heat_counts_inquiries_per_region_not_per_parcel()
    {
        // Two lots in the same district count together, and the region's pin is their average.
        var agdaoA = new Parcel
        {
            Id = Guid.NewGuid(), Label = "Agdao Lot 5", Latitude = 7.10, Longitude = 125.61
        };
        var agdaoB = new Parcel
        {
            Id = Guid.NewGuid(), Label = "Agdao Lot 8", Latitude = 7.20, Longitude = 125.63
        };
        var toril = new Parcel { Id = Guid.NewGuid(), Label = "Toril Lot 1" };
        var contact = new Contact { FullName = "Buyer" };

        Lead LeadOn(Parcel parcel, int daysAgo) => new()
        {
            Contact = contact, Parcel = parcel, ParcelId = parcel.Id, AssignedStaffId = AgentA,
            Stage = LeadStage.New, CreatedAtUtc = Now.AddDays(-daysAgo)
        };

        var source = new BiSource(
            [],
            [LeadOn(agdaoA, 3), LeadOn(agdaoB, 4), LeadOn(agdaoA, 5), LeadOn(toril, 2), LeadOn(agdaoA, 200)],
            [], [], [], Stages);

        var snapshot = BiCalculator.Build(source, new BiFilter(BiPeriod.Last30Days, null), Now);

        Assert.Equal(2, snapshot.Heat.Count);
        Assert.Equal("Agdao", snapshot.Heat[0].Label);
        Assert.Equal(3, snapshot.Heat[0].Inquiries);
        Assert.Equal(7.15, snapshot.Heat[0].Latitude!.Value, 3);
        Assert.Equal(125.62, snapshot.Heat[0].Longitude!.Value, 3);
        Assert.Equal("Toril", snapshot.Heat[1].Label);
        Assert.Equal(1, snapshot.Heat[1].Inquiries);
        Assert.Null(snapshot.Heat[1].Latitude);
    }

    [Fact]
    public void Heat_places_a_boundary_only_parcel_at_the_centre_of_its_boundary()
    {
        // A parcel plotted in the app stores a polygon and no marker, so the map pin is the
        // centre of the boundary. Without it the demand map stays on the fallback grid.
        var boundary = ParcelGeometry.BuildPolygonGeoJson(
        [
            new ParcelCoordinate(125.60, 7.10),
            new ParcelCoordinate(125.62, 7.10),
            new ParcelCoordinate(125.62, 7.12),
            new ParcelCoordinate(125.60, 7.12)
        ]);
        var parcel = new Parcel { Id = Guid.NewGuid(), Label = "Maa Lot 4", GeoJson = boundary };
        var contact = new Contact { FullName = "Buyer" };
        var lead = new Lead
        {
            Contact = contact, Parcel = parcel, ParcelId = parcel.Id, AssignedStaffId = AgentA,
            Stage = LeadStage.New, CreatedAtUtc = Now.AddDays(-2)
        };

        var source = new BiSource([], [lead], [], [], [], Stages);
        var snapshot = BiCalculator.Build(source, new BiFilter(BiPeriod.Last30Days, null), Now);

        var point = Assert.Single(snapshot.Heat);
        Assert.Equal("Maa", point.Label);
        Assert.Equal(7.11, point.Latitude!.Value, 3);
        Assert.Equal(125.61, point.Longitude!.Value, 3);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"type\":\"Polygon\",\"coordinates\":[]}")]
    public void Boundary_centre_is_null_when_the_stored_geometry_is_not_a_polygon(string? geoJson)
    {
        Assert.Null(ParcelGeometry.PolygonCentroid(geoJson));
    }

    [Theory]
    [InlineData("Agdao Lot 5", null, "Agdao")]
    [InlineData("Blk 4 Lot 9", "265 sqm residential lot in Maa, Davao City.", "Maa")]
    [InlineData(null, "400 sqm lot in Calinan, Davao City", "Calinan")]
    [InlineData("Warehouse", null, ParcelRegion.Unspecified)]
    public void Region_is_read_from_the_parcel_wording(string? label, string? description, string expected)
    {
        Assert.Equal(expected, ParcelRegion.For(label, description));
    }

    [Fact]
    public void Funnel_uses_the_tenants_configured_stage_names()
    {
        BiStage[] renamed =
        [
            new(LeadStage.New, "New", 0),
            new(LeadStage.Contacted, "Site visit", 1),
            new(LeadStage.Closed, "Won", 2)
        ];
        var lead = new Lead
        {
            Contact = new Contact { FullName = "Maria Santos" },
            Parcel = new Parcel { Label = "Blk 1 Lot 1" },
            AssignedStaffId = AgentA,
            Stage = LeadStage.Contacted,
            CreatedAtUtc = Now.AddDays(-2)
        };

        var snapshot = BiCalculator.Build(
            new BiSource([], [lead], [], [], [], renamed),
            new BiFilter(BiPeriod.Last90Days, null),
            Now);

        var funnel = snapshot.Charts.Single(chart => chart.Key == "funnel");
        Assert.Equal(["New", "Site visit", "Won"], funnel.Categories);
        Assert.Equal(1m, funnel.Series[0].Values[1]);

        var table = Assert.IsType<BiDrilldown>(snapshot.Find("funnel"));
        Assert.Equal("Site visit", table.Rows[0].Cells[3]);
    }

    [Fact]
    public void Pretty_formats_enums_for_the_dashboard()
    {
        Assert.Equal("Fully paid", BiCalculator.Pretty(DealStatus.FullyPaid));
        Assert.Equal("Bank transfer", BiCalculator.Pretty(PaymentMethod.BankTransfer));
        Assert.Equal("GCash", BiCalculator.Pretty(PaymentMethod.GCash));
        Assert.Equal("Paid — review", BiCalculator.Pretty(CommissionStatus.PaidNeedsReview));
    }

    [Fact]
    public void Chart_hit_testing_resolves_categories_rows_and_donut_slices()
    {
        var plot = new Rectangle(100, 50, 600, 300);

        Assert.Equal(0, BiChartControl.CategoryAtX(plot, 6, 101));
        Assert.Equal(5, BiChartControl.CategoryAtX(plot, 6, 699));
        Assert.Equal(-1, BiChartControl.CategoryAtX(plot, 6, 99));

        Assert.Equal(0, BiChartControl.RowAtY(plot, 5, 51));
        Assert.Equal(4, BiChartControl.RowAtY(plot, 5, 349));
        Assert.Equal(-1, BiChartControl.RowAtY(plot, 5, 49));

        var center = new PointF(300, 200);
        var values = new[] { 75m, 25m };
        Assert.Equal(0, BiChartControl.DonutSliceAt(new Point(300, 140), center, 100, 50, values));
        Assert.Equal(0, BiChartControl.DonutSliceAt(new Point(360, 200), center, 100, 50, values));
        Assert.Equal(1, BiChartControl.DonutSliceAt(new Point(240, 140), center, 100, 50, values));
        Assert.Equal(-1, BiChartControl.DonutSliceAt(new Point(300, 200), center, 100, 50, values));
    }

    [Fact]
    public void Dashboard_reflows_its_card_grids_for_the_minimum_and_a_wide_window()
    {
        using var view = new BusinessIntelligenceView();
        view.ShowDashboard(BiCalculator.Build(Source(), BiFilter.Default, Now));

        // A wide window: six KPI cards in one row and three chart columns.
        view.Size = new Size(1650, 1000);
        view.ShowDashboard(BiCalculator.Build(Source(), BiFilter.Default, Now));
        var kpiGrid = GridHosting(view, child => child is BiKpiCard);
        var chartGrid = ChartGrid(view);
        Assert.Equal(6, kpiGrid.ColumnCount);
        Assert.Equal(1, kpiGrid.RowCount);
        Assert.Equal(3, chartGrid.ColumnCount);
        Assert.Equal(3, chartGrid.RowCount);

        // The 1100 px minimum window leaves this view 765 px. A resize alone must reflow it to
        // three KPI columns and two chart columns, not to the one-chart-wide layout.
        view.Size = new Size(765, 650);
        Assert.Equal(3, kpiGrid.ColumnCount);
        Assert.Equal(2, kpiGrid.RowCount);
        Assert.Equal(2, chartGrid.ColumnCount);
        Assert.Equal(5, chartGrid.RowCount);

        // The donut keeps a readable legend column at the narrowest two-column chart width.
        var plot = new Rectangle(0, 0, 330, 220);
        var radius = BiChartControl.DonutRadius(plot);
        var legendLeft = radius + 6 + radius + 16;
        Assert.True(plot.Width - legendLeft - 46 >= 100,
            $"legend column was {plot.Width - legendLeft - 46:F0} px at radius {radius:F0}");
        Assert.True(radius <= plot.Height / 2.0 - 4);

        // Every card sits in a distinct cell and none is squeezed out of the grid.
        Assert.Equal(6, kpiGrid.Controls.Count);
        Assert.All(kpiGrid.Controls.Cast<Control>(), card => Assert.True(card.Width > 0 && card.Height > 0));
        // Nine chart cards: the seven the calculator has always produced, "Deleted campaigns by
        // reason", and "Campaign results" for the goals the campaign flow sets.
        Assert.Equal(9, chartGrid.Controls.Count);
        var cells = chartGrid.Controls.Cast<Control>()
            .Select(card => chartGrid.GetCellPosition(card))
            .ToList();
        Assert.Equal(cells.Count, cells.Distinct().Count());

        // The demand map is not a chart cell any more: it owns the full-width row under the grid,
        // so an admin reads the whole city instead of a squeezed third of a row.
        var heat = Descendants(view).OfType<InquiryHeatMap>().Single();
        var rank = Descendants(view).OfType<HeatRankList>().Single();
        Assert.Same(heat.Parent, rank.Parent);
        var heatCard = Assert.IsType<Card>(heat.Parent!.Parent!.Parent);
        var content = Assert.IsType<TableLayoutPanel>(heatCard.Parent);
        Assert.Equal(3, content.GetRow(heatCard));
        Assert.Equal(0, content.GetColumn(heatCard));
        Assert.Equal(1, content.GetColumnSpan(heatCard));
        Assert.DoesNotContain(chartGrid.Controls.Cast<Control>(),
            child => child is Card card && card.Content.Controls.OfType<InquiryHeatMap>().Any());
        Assert.True(heatCard.Width > content.ClientSize.Width / 2,
            $"the map row was {heatCard.Width} px inside a {content.ClientSize.Width} px page");
        Assert.True(heatCard.Height >= heatCard.Width / 5,
            $"the map card was {heatCard.Width}x{heatCard.Height}, too short to show a city");
    }

    [Fact]
    public void Deleted_campaigns_stay_on_the_dashboard_with_their_reason()
    {
        var source = Source() with
        {
            DeletedCampaigns =
            [
                new Campaign
                {
                    Name = "December offer", DeletionReason = CampaignDeletionReason.NoResponse,
                    DeletedAtUtc = Now.AddDays(-3), Channel = CampaignChannel.Sms
                },
                new Campaign
                {
                    Name = "January offer", DeletionReason = CampaignDeletionReason.WrongAudience,
                    DeletedAtUtc = Now.AddDays(-2), Channel = CampaignChannel.Email
                }
            ]
        };

        var snapshot = BiCalculator.Build(source, BiFilter.Default, Now);

        var chart = Assert.IsType<BiChart>(
            snapshot.Charts.Single(item => item.Key == "campaigns-deleted"));
        var noResponse = chart.Categories.ToList().IndexOf("No response");
        Assert.True(noResponse >= 0);
        Assert.Equal(1m, chart.Series[0].Values[noResponse]);

        var table = Assert.IsType<BiDrilldown>(snapshot.Find("campaigns-deleted"));
        Assert.Equal(2, table.Rows.Count);
        // Newest deletion first, with the reason in the fourth column.
        Assert.Equal("January offer", table.Rows[0].Cells[1]);
        Assert.Equal("Wrong audience", table.Rows[0].Cells[3]);
    }

    [Fact]
    public void Filter_card_grows_to_hold_every_filter_at_the_minimum_window()
    {
        using var view = new BusinessIntelligenceView();
        // The shell leaves this view 765 px in the 1100 px minimum window.
        view.Size = new Size(765, 700);
        view.ShowDashboard(BiCalculator.Build(Source(), BiFilter.Default, Now));
        view.PerformLayout();

        var card = Descendants(view).OfType<Card>().Single(item => item.Name == "_filterCard");
        var filters = Descendants(view).OfType<FlowLayoutPanel>()
            .Single(item => item.Name == "_filterRow");
        var actions = Descendants(view).OfType<FlowLayoutPanel>()
            .Single(item => item.Name == "_actionRow");

        // Both rows are inside the card's content area, so no filter and no button is cut off.
        Assert.True(filters.Bottom <= card.Content.ClientSize.Height,
            $"filters reached {filters.Bottom} px in a {card.Content.ClientSize.Height} px card");
        Assert.True(actions.Bottom <= card.Content.ClientSize.Height,
            $"actions reached {actions.Bottom} px in a {card.Content.ClientSize.Height} px card");
        // The narrow window wraps the filters, so the card is taller than one row of them.
        Assert.True(card.Height > filters.Height,
            $"card {card.Height} px did not grow past one filter row of {filters.Height} px");
    }

    // ---------------------------------------------------------------- layout helpers

    private static TableLayoutPanel GridHosting(Control root, Func<Control, bool> predicate) =>
        Descendants(root).OfType<TableLayoutPanel>()
            .First(grid => grid.Controls.Cast<Control>().Any(predicate));

    private static TableLayoutPanel ChartGrid(Control root) =>
        Descendants(root).OfType<TableLayoutPanel>()
            .First(grid => grid.Controls.Cast<Control>().Any(child =>
                child is Card card && card.Content.Controls.OfType<BiChartControl>().Any()));

    private static IEnumerable<Control> Descendants(Control root)
    {
        foreach (Control child in root.Controls)
        {
            yield return child;
            foreach (var nested in Descendants(child)) yield return nested;
        }
    }

    // ---------------------------------------------------------------- fixture

    private static BiSource Source()
    {
        var contact = new Contact { FullName = "Maria Santos", Source = LeadSource.Referral };
        var parcel = new Parcel { Label = "Blk 1 Lot 1" };
        var openLead = new Lead
        {
            Contact = contact,
            Parcel = parcel,
            AssignedStaffId = AgentA,
            Stage = LeadStage.Contacted,
            CreatedAtUtc = Now.AddDays(-10),
            LastActivityAtUtc = Now.AddDays(-1)
        };

        var active = new Deal
        {
            Lead = openLead,
            Contact = contact,
            Parcel = parcel,
            AgentStaffId = AgentA,
            Price = 1_000_000m,
            Status = DealStatus.Current,
            IsActive = true,
            CreatedAtUtc = Now.AddDays(-9),
            ConfirmedAtUtc = Now.AddDays(-9)
        };
        active.Payments.Add(new Payment
        {
            Deal = active, Amount = 300_000m, Status = PaymentStatus.Confirmed,
            PaidAtUtc = Now.AddDays(-2), ReceiptNo = "DEMO-001", Method = PaymentMethod.Cash
        });
        active.Payments.Add(new Payment
        {
            Deal = active, Amount = 50_000m, Status = PaymentStatus.AwaitingAdmin,
            PaidAtUtc = Now.AddDays(-1), ReceiptNo = "DEMO-002", Method = PaymentMethod.GCash
        });

        var cancelled = new Deal
        {
            Lead = openLead,
            AgentStaffId = AgentA,
            Price = 900_000m,
            Status = DealStatus.Cancelled,
            IsActive = false,
            CreatedAtUtc = Now.AddDays(-20)
        };

        var secondContact = new Contact { FullName = "Jose Reyes", Source = LeadSource.Signboard };
        var closedForB = new Deal
        {
            Lead = new Lead
            {
                Contact = secondContact,
                Parcel = new Parcel { Label = "Blk 2 Lot 4" },
                AssignedStaffId = AgentB,
                Stage = LeadStage.Closed,
                CreatedAtUtc = Now.AddDays(-40)
            },
            AgentStaffId = AgentB,
            Price = 2_000_000m,
            Status = DealStatus.FullyPaid,
            IsActive = false,
            CreatedAtUtc = Now.AddDays(-40),
            ConfirmedAtUtc = Now.AddDays(-5)
        };

        var staff = new List<Staff>
        {
            new() { Id = AgentA, FullName = "Ana Cruz", Role = Roles.Agent, IsActive = true },
            new() { Id = AgentB, FullName = "Bruno Reyes", Role = Roles.Agent, IsActive = true }
        };

        var commissions = new List<Commission>
        {
            new()
            {
                Deal = active, RecipientKind = CommissionRecipientKind.Staff, RecipientStaffId = AgentA,
                Amount = 50_000m, Status = CommissionStatus.Pending
            },
            new()
            {
                Deal = closedForB, RecipientKind = CommissionRecipientKind.Staff, RecipientStaffId = AgentB,
                Amount = 50_000m, Status = CommissionStatus.Pending
            }
        };

        var bonuses = new List<ReferralBonus>
        {
            new()
            {
                Deal = active, ReferrerName = "Referral", Amount = 10_000m,
                Status = CommissionStatus.Pending
            },
            new()
            {
                Deal = closedForB, ReferrerName = "Referral", Amount = 15_000m,
                Status = CommissionStatus.Paid, PaidAtUtc = Now.AddDays(-3)
            }
        };

        return new BiSource([active, cancelled, closedForB], [openLead], commissions, bonuses, staff, Stages);
    }

    private static BiServiceCase Case(
        ServiceCaseKind kind,
        ServiceCaseStatus status,
        string party,
        Guid agentId,
        string? details = null,
        string? resolution = null,
        int? rating = null)
    {
        var contact = new Contact { FullName = party };
        return new BiServiceCase(
            new ServiceCase
            {
                Kind = kind,
                Status = status,
                Contact = contact,
                ContactId = contact.Id,
                OccurredAtUtc = Now.AddDays(-1),
                Summary = $"{kind} summary",
                Details = details,
                ResolutionNote = resolution,
                Rating = rating
            },
            new HashSet<Guid> { agentId });
    }

    private static BiKpi Kpi(BiSnapshot snapshot, string key) =>
        snapshot.Kpis.Single(kpi => kpi.Key == key);

    private static string AgentNameFor(BiSnapshot snapshot)
    {
        var agents = Assert.IsType<BiChart>(snapshot.Charts.Single(chart => chart.Key == "agents"));
        return Assert.Single(agents.Categories);
    }
}
