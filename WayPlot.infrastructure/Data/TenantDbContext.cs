using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;

namespace WayPlot.infrastructure.Data;

/// <summary>
/// The one shared tenant schema. Every tenant database has these same tables.
/// Create it through ITenantDbContextFactory with that tenant's connection string.
/// </summary>
public class TenantDbContext : DbContext
{
    private readonly ICurrentUser _user;
    private readonly IClock _clock;

    public TenantDbContext(DbContextOptions<TenantDbContext> options, ICurrentUser user, IClock clock) : base(options)
    {
        _user = user;
        _clock = clock;
    }

    /// <summary>Set true while the backup service marks rows Synced, so audit fields and Version are left alone.</summary>
    public bool SuppressAudit { get; set; }
    public bool IsReadOnlySession => _user.ReadOnly && !_user.IsSystemOperation;

    public DbSet<Staff> Staffs => Set<Staff>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<BranchCommissionSplit> BranchCommissionSplits => Set<BranchCommissionSplit>();
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<ActionDismissalRecord> ActionDismissals => Set<ActionDismissalRecord>();
    public DbSet<OutboxEntry> Outbox => Set<OutboxEntry>();
    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<Parcel> Parcels => Set<Parcel>();
    public DbSet<Utility> Utilities => Set<Utility>();
    public DbSet<ParcelUtility> ParcelUtilities => Set<ParcelUtility>();
    public DbSet<ParcelPhoto> ParcelPhotos => Set<ParcelPhoto>();
    public DbSet<ParcelPhotoData> ParcelPhotoData => Set<ParcelPhotoData>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<ExternalReferrer> ExternalReferrers => Set<ExternalReferrer>();
    public DbSet<ContactReferral> ContactReferrals => Set<ContactReferral>();
    public DbSet<DuplicateInquiry> DuplicateInquiries => Set<DuplicateInquiry>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Interaction> Interactions => Set<Interaction>();
    public DbSet<StageHistory> StageHistories => Set<StageHistory>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Commission> Commissions => Set<Commission>();
    public DbSet<CommissionRuleVersionRecord> CommissionRuleVersions => Set<CommissionRuleVersionRecord>();
    public DbSet<CommissionRuleAgentOverride> CommissionRuleAgentOverrides => Set<CommissionRuleAgentOverride>();
    public DbSet<CommissionRuleParcelOverride> CommissionRuleParcelOverrides => Set<CommissionRuleParcelOverride>();
    public DbSet<ReferralBonus> ReferralBonuses => Set<ReferralBonus>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentData> DocumentData => Set<DocumentData>();
    public DbSet<LandownerPayout> LandownerPayouts => Set<LandownerPayout>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignFilterParcel> CampaignFilterParcels => Set<CampaignFilterParcel>();
    public DbSet<CampaignFilterTemperature> CampaignFilterTemperatures => Set<CampaignFilterTemperature>();
    public DbSet<CampaignAudienceMember> CampaignAudienceMembers => Set<CampaignAudienceMember>();
    public DbSet<CampaignPromotion> CampaignPromotions => Set<CampaignPromotion>();
    public DbSet<MessageLog> MessageLogs => Set<MessageLog>();
    public DbSet<ServiceCase> ServiceCases => Set<ServiceCase>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<decimal>().HavePrecision(18, 2);
        // Enums are stored as text so rows are readable in SSMS.
        c.Properties<SyncStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<ParcelStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<ContactType>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<LeadSource>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<LeadStage>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<InteractionType>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<InteractionChannel>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<InteractionDirection>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<ComplaintStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<DealStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<DealMoneyOutcome>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<PaymentStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<PaymentMethod>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<CommissionStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<DocumentType>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<CampaignStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<CampaignChannel>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<MessageKind>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<MessageLogStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<ServiceCaseKind>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<ServiceCaseStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<CampaignDeletionReason>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<ReferrerKind>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<CommissionRecipientKind>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<LeadTemperature>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<CommissionCalculationType>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<CommissionPayableTiming>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Soft-delete filter and the Version concurrency token on every syncable table.
        Base<Staff>(b); Base<Branch>(b); Base<BranchCommissionSplit>(b); Base<Setting>(b); Base<ActionDismissalRecord>(b);
        Base<Owner>(b); Base<Parcel>(b); Base<Utility>(b); Base<ParcelUtility>(b); Base<ParcelPhoto>(b); Base<ParcelPhotoData>(b);
        Base<Contact>(b); Base<ExternalReferrer>(b); Base<ContactReferral>(b); Base<DuplicateInquiry>(b);
        Base<Lead>(b); Base<Interaction>(b); Base<StageHistory>(b); Base<Deal>(b);
        Base<Payment>(b); Base<Commission>(b); Base<CommissionRuleVersionRecord>(b);
        Base<CommissionRuleAgentOverride>(b); Base<CommissionRuleParcelOverride>(b);
        Base<ReferralBonus>(b); Base<Document>(b); Base<DocumentData>(b); Base<LandownerPayout>(b);
        Base<Campaign>(b); Base<CampaignFilterParcel>(b); Base<CampaignFilterTemperature>(b);
        Base<CampaignAudienceMember>(b); Base<CampaignPromotion>(b); Base<MessageLog>(b); Base<ServiceCase>(b);

        b.Entity<Staff>(e =>
        {
            e.Property(s => s.Username).HasMaxLength(100).IsRequired();
            e.HasIndex(s => s.UserId).IsUnique();
            e.HasOne<Branch>().WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Branch>(e =>
        {
            e.Property(branch => branch.Name).HasMaxLength(120).IsRequired();
            e.HasIndex(branch => branch.Name).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        b.Entity<BranchCommissionSplit>(e =>
        {
            e.ToTable("BranchCommissionSplits", t =>
            {
                t.HasCheckConstraint(
                    "CK_BranchCommissionSplits_PercentRange",
                    "[CompanyPercent] >= 0 AND [CompanyPercent] <= 100 " +
                    "AND [BranchPercent] >= 0 AND [BranchPercent] <= 100 " +
                    "AND [AgentPercent] >= 0 AND [AgentPercent] <= 100");
                t.HasCheckConstraint(
                    "CK_BranchCommissionSplits_Total",
                    "[CompanyPercent] + [BranchPercent] + [AgentPercent] = 100");
            });
            e.Property(s => s.CompanyPercent).HasPrecision(5, 2);
            e.Property(s => s.BranchPercent).HasPrecision(5, 2);
            e.Property(s => s.AgentPercent).HasPrecision(5, 2);
            e.HasOne(s => s.Branch).WithMany().HasForeignKey(s => s.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(s => s.BranchId).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_BranchCommissionSplits_BranchId");
        });

        b.Entity<Setting>(e =>
        {
            e.Property(s => s.Key).HasMaxLength(100).IsRequired();
            e.HasIndex(s => s.Key).IsUnique();
        });

        b.Entity<ActionDismissalRecord>(e =>
        {
            e.ToTable("ActionDismissals");
            e.Property(d => d.Signature).HasMaxLength(200).IsRequired();
            e.HasOne(d => d.Staff).WithMany().HasForeignKey(d => d.StaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(d => new { d.StaffId, d.Signature }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_ActionDismissals_Staff_Signature");
            e.HasIndex(d => new { d.StaffId, d.DismissedAtUtc });
        });

        b.Entity<Parcel>(e =>
        {
            e.Property(p => p.Label).HasMaxLength(60).IsRequired();
            e.HasIndex(p => p.Label).IsUnique().HasFilter("[IsDeleted] = 0").HasDatabaseName("UX_Parcel_Label");
            e.HasIndex(p => p.AssignedStaffId);
            e.HasIndex(p => p.BranchId);
            e.HasOne<Staff>().WithMany().HasForeignKey(p => p.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(p => p.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Utility>(e =>
        {
            e.ToTable("Utilities");
            e.Property(u => u.Name).HasMaxLength(60).IsRequired();
            e.HasIndex(u => u.Name).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_Utilities_Name");
        });

        b.Entity<ParcelUtility>(e =>
        {
            e.ToTable("ParcelUtilities");
            e.HasOne(pu => pu.Parcel).WithMany(p => p.ParcelUtilities)
                .HasForeignKey(pu => pu.ParcelId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(pu => pu.Utility).WithMany()
                .HasForeignKey(pu => pu.UtilityId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(pu => new { pu.ParcelId, pu.UtilityId }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_ParcelUtilities_Parcel_Utility");
            e.HasIndex(pu => pu.UtilityId);
        });

        b.Entity<ParcelPhotoData>(e =>
        {
            e.HasIndex(data => data.ParcelPhotoId).IsUnique();
            e.HasOne<ParcelPhoto>().WithOne().HasForeignKey<ParcelPhotoData>(data => data.ParcelPhotoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Contact>(e =>
        {
            e.Property(c => c.FullName).HasMaxLength(150).IsRequired();
            e.Property(c => c.PhoneNormalized).HasMaxLength(11);
            e.Property(c => c.Email).HasMaxLength(200);
            // The database itself refuses a second contact with the same phone.
            e.HasIndex(c => c.PhoneNormalized).IsUnique()
                .HasFilter("[PhoneNormalized] IS NOT NULL AND [IsDeleted] = 0")
                .HasDatabaseName("UX_Contact_Phone");
            e.HasIndex(c => c.Email).IsUnique()
                .HasFilter("[Email] IS NOT NULL AND [IsDeleted] = 0")
                .HasDatabaseName("UX_Contact_Email");
            e.HasIndex(c => c.AssignedStaffId);
            e.HasIndex(c => c.BranchId);
            e.HasOne<Staff>().WithMany().HasForeignKey(c => c.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(c => c.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ExternalReferrer>(e =>
        {
            e.ToTable("ExternalReferrers");
            e.Property(r => r.FullName).HasMaxLength(150).IsRequired();
            e.Property(r => r.Phone).HasMaxLength(30).IsRequired();
            e.Property(r => r.PhoneNormalized).HasMaxLength(11);
            e.HasIndex(r => r.PhoneNormalized).IsUnique()
                .HasFilter("[PhoneNormalized] IS NOT NULL AND [IsDeleted] = 0")
                .HasDatabaseName("UX_ExternalReferrers_PhoneNormalized");
        });

        b.Entity<ContactReferral>(e =>
        {
            e.ToTable("ContactReferrals", table => table.HasCheckConstraint(
                "CK_ContactReferrals_ExactlyOneReferrer",
                "([Kind] = N'Contact' AND [ReferrerContactId] IS NOT NULL AND [ReferrerContactId] <> [ContactId] AND [ReferrerStaffId] IS NULL AND [ExternalReferrerId] IS NULL) OR " +
                "([Kind] = N'Staff' AND [ReferrerStaffId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ExternalReferrerId] IS NULL) OR " +
                "([Kind] = N'External' AND [ExternalReferrerId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ReferrerStaffId] IS NULL)"));
            e.HasOne(r => r.Contact).WithOne(c => c.Referral)
                .HasForeignKey<ContactReferral>(r => r.ContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => r.ContactId).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_ContactReferrals_ContactId");
            e.HasOne(r => r.ReferrerContact).WithMany().HasForeignKey(r => r.ReferrerContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.ReferrerStaff).WithMany().HasForeignKey(r => r.ReferrerStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.ExternalReferrer).WithMany().HasForeignKey(r => r.ExternalReferrerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(r => r.ReferrerContactId);
            e.HasIndex(r => r.ReferrerStaffId);
            e.HasIndex(r => r.ExternalReferrerId);
        });

        b.Entity<DuplicateInquiry>(e =>
        {
            e.Property(inquiry => inquiry.Details).IsRequired();
            e.HasIndex(inquiry => new { inquiry.ContactId, inquiry.OccurredAtUtc });
            e.HasOne(inquiry => inquiry.Contact).WithMany().HasForeignKey(inquiry => inquiry.ContactId);
            e.HasOne(inquiry => inquiry.Parcel).WithMany().HasForeignKey(inquiry => inquiry.ParcelId);
            e.HasOne<Staff>().WithMany().HasForeignKey(inquiry => inquiry.RecordedByStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Lead>(e =>
        {
            e.HasIndex(l => l.AssignedStaffId);
            e.HasIndex(l => l.ParcelId);
            e.HasIndex(l => l.BranchId);
            e.HasIndex(l => new { l.Id, l.ContactId, l.ParcelId }).IsUnique()
                .HasDatabaseName("UX_Lead_Id_ContactId_ParcelId");
            e.HasOne<Staff>().WithMany().HasForeignKey(l => l.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(l => l.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Deal>(e =>
        {
            e.Property(d => d.TerminationReason).HasMaxLength(500);
            e.Property(d => d.RefundedAmount).HasPrecision(18, 2);
            // Deal contact and parcel are immutable snapshots of the lead at deal creation.
            e.HasOne(d => d.Lead).WithMany()
                .HasForeignKey(d => new { d.LeadId, d.ContactId, d.ParcelId })
                .HasPrincipalKey(l => new { l.Id, l.ContactId, l.ParcelId })
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(d => d.AgentStaffId);
            e.HasIndex(d => d.BranchId);
            e.HasIndex(d => d.ParcelId).IsUnique()
                .HasFilter("[IsActive] = 1 AND [IsDeleted] = 0")
                .HasDatabaseName("UX_Deal_OneActivePerParcel");
            e.HasOne<Staff>().WithMany().HasForeignKey(d => d.AgentStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(d => d.ConfirmedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(d => d.TerminatedByStaffId);
            e.HasOne<Staff>().WithMany().HasForeignKey(d => d.TerminatedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(d => d.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Payment>(e =>
        {
            e.Property(p => p.ReceiptNo).HasMaxLength(50).IsRequired();
            e.HasIndex(p => p.ReceiptNo).IsUnique().HasFilter("[IsDeleted] = 0").HasDatabaseName("UX_Payment_Receipt");
            e.HasOne<Staff>().WithMany().HasForeignKey(p => p.RecordedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(p => p.ConfirmedByStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Commission>(e =>
        {
            e.ToTable(table => table.HasCheckConstraint(
                "CK_Commissions_RecipientKind",
                "([RecipientKind] = N'Company' AND [RecipientStaffId] IS NULL) OR " +
                "([RecipientKind] = N'Staff' AND [RecipientStaffId] IS NOT NULL)"));
            e.HasIndex(commission => commission.RecipientStaffId);
            e.HasOne(commission => commission.RecipientStaff).WithMany()
                .HasForeignKey(commission => commission.RecipientStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<CommissionRuleVersionRecord>(e =>
        {
            e.ToTable("CommissionRuleVersions");
            e.Property(v => v.ChangedBy).HasMaxLength(100).IsRequired();
            e.HasIndex(v => v.RuleVersion).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CommissionRuleVersions_RuleVersion");
        });

        b.Entity<CommissionRuleAgentOverride>(e =>
        {
            e.ToTable("CommissionRuleAgentOverrides");
            e.HasOne(o => o.RuleVersion).WithMany(v => v.AgentOverrides)
                .HasForeignKey(o => o.RuleVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Staff).WithMany()
                .HasForeignKey(o => o.StaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(o => new { o.RuleVersionId, o.StaffId }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CommissionRuleAgentOverrides_Version_Staff");
            e.HasIndex(o => o.StaffId);
        });

        b.Entity<CommissionRuleParcelOverride>(e =>
        {
            e.ToTable("CommissionRuleParcelOverrides");
            e.HasOne(o => o.RuleVersion).WithMany(v => v.ParcelOverrides)
                .HasForeignKey(o => o.RuleVersionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(o => o.Parcel).WithMany()
                .HasForeignKey(o => o.ParcelId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(o => new { o.RuleVersionId, o.ParcelId }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CommissionRuleParcelOverrides_Version_Parcel");
            e.HasIndex(o => o.ParcelId);
        });

        b.Entity<ReferralBonus>(e =>
        {
            e.Property(bonus => bonus.ReferrerName).HasMaxLength(150).IsRequired();
            e.ToTable(table => table.HasCheckConstraint(
                "CK_ReferralBonuses_ExactlyOneReferrer",
                "([ReferrerKind] = N'Contact' AND [ReferrerContactId] IS NOT NULL AND [ReferrerStaffId] IS NULL AND [ExternalReferrerId] IS NULL) OR " +
                "([ReferrerKind] = N'Staff' AND [ReferrerStaffId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ExternalReferrerId] IS NULL) OR " +
                "([ReferrerKind] = N'External' AND [ExternalReferrerId] IS NOT NULL AND [ReferrerContactId] IS NULL AND [ReferrerStaffId] IS NULL)"));
            e.HasIndex(bonus => bonus.DealId).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_ReferralBonuses_DealId");
            e.HasOne(bonus => bonus.ReferrerContact).WithMany().HasForeignKey(bonus => bonus.ReferrerContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(bonus => bonus.ReferrerStaff).WithMany().HasForeignKey(bonus => bonus.ReferrerStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(bonus => bonus.ExternalReferrer).WithMany().HasForeignKey(bonus => bonus.ExternalReferrerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(bonus => bonus.ReferrerContactId);
            e.HasIndex(bonus => bonus.ExternalReferrerId);
        });

        b.Entity<Document>(e =>
        {
            e.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Documents_ExactlyOneTarget",
                    "([DealId] IS NOT NULL AND [ParcelId] IS NULL) OR ([DealId] IS NULL AND [ParcelId] IS NOT NULL)");
                table.HasCheckConstraint(
                    "CK_Documents_TypeMatchesTarget",
                    "([DealId] IS NOT NULL AND [ParcelId] IS NULL AND [Type] IN (N'Contract', N'DeedOfSale', N'BuyerId', N'Receipt')) OR " +
                    "([ParcelId] IS NOT NULL AND [DealId] IS NULL AND [Type] IN (N'Title', N'TaxDeclaration'))");
            });
            e.HasOne(document => document.Deal).WithMany().HasForeignKey(document => document.DealId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(document => document.Parcel).WithMany().HasForeignKey(document => document.ParcelId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(document => document.UploadedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<DocumentData>(e =>
        {
            e.Property(data => data.ContentType).HasMaxLength(100).IsRequired();
            e.Property(data => data.Content).IsRequired();
            e.HasIndex(data => data.DocumentId).IsUnique();
            e.HasOne<Document>().WithOne().HasForeignKey<DocumentData>(data => data.DocumentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<LandownerPayout>(e =>
        {
            e.HasIndex(payout => payout.RecordedByStaffId);
            e.HasOne<Staff>().WithMany().HasForeignKey(payout => payout.RecordedByStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Interaction>(e =>
            e.HasOne<Staff>().WithMany().HasForeignKey(interaction => interaction.LoggedByStaffId).OnDelete(DeleteBehavior.Restrict));

        b.Entity<StageHistory>(e =>
            e.HasOne<Staff>().WithMany().HasForeignKey(history => history.ChangedByStaffId).OnDelete(DeleteBehavior.Restrict));

        b.Entity<Campaign>(e =>
        {
            e.Property(campaign => campaign.Name).HasMaxLength(120).IsRequired();
            e.Property(campaign => campaign.Offer).HasMaxLength(200);

            e.Property(campaign => campaign.Subject).HasMaxLength(200);
            e.Property(campaign => campaign.Body).HasMaxLength(2000).IsRequired();
            e.Property(campaign => campaign.ReviewNote).HasMaxLength(500);
            e.Property(campaign => campaign.Reason).HasMaxLength(500).IsRequired();
            e.Property(campaign => campaign.OriginKpiKey).HasMaxLength(60);
            e.Property(campaign => campaign.OriginRowKey).HasMaxLength(200);
            e.Property(campaign => campaign.DeletionNote).HasMaxLength(500);
            // Campaign redesign: a goal the dashboard can measure, the audit baseline, and the
            // numbers shown when the campaign was deleted. Enums are stored as text, never numbers.
            e.Property(campaign => campaign.GoalMetric).HasConversion<string>().HasMaxLength(40);
            e.Property(campaign => campaign.GoalTarget).HasPrecision(18, 2);
            e.Property(campaign => campaign.BaselineMeasure).HasPrecision(18, 2);
            e.Property(campaign => campaign.BaselineSnapshot).HasMaxLength(1000);
            e.Property(campaign => campaign.MetricsSnapshotAtDelete).HasMaxLength(500);
            e.HasIndex(campaign => new { campaign.GoalMetric, campaign.MarkedSentAtUtc });
            e.HasIndex(campaign => new { campaign.Status, campaign.UpdatedAtUtc });
            e.HasIndex(campaign => campaign.CreatedByStaffId);
            e.HasIndex(campaign => campaign.BranchId);
            e.HasIndex(campaign => campaign.SubmittedByStaffId);
            e.HasIndex(campaign => campaign.ReviewedByStaffId);
            e.HasIndex(campaign => campaign.MarkedSentByStaffId);
            // The dashboard reads deleted campaigns by reason, so that column is indexed.
            e.HasIndex(campaign => new { campaign.DeletionReason, campaign.DeletedAtUtc });
            e.HasOne<Staff>().WithMany().HasForeignKey(campaign => campaign.CreatedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(campaign => campaign.DeletedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(campaign => campaign.SubmittedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(campaign => campaign.ReviewedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(campaign => campaign.MarkedSentByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(campaign => campaign.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<CampaignFilterParcel>(e =>
        {
            e.ToTable("CampaignFilterParcels");
            e.HasOne(f => f.Campaign).WithMany(c => c.FilterParcels)
                .HasForeignKey(f => f.CampaignId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(f => f.Parcel).WithMany()
                .HasForeignKey(f => f.ParcelId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(f => new { f.CampaignId, f.ParcelId }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CampaignFilterParcels_Campaign_Parcel");
            e.HasIndex(f => f.ParcelId);
        });

        b.Entity<CampaignFilterTemperature>(e =>
        {
            e.ToTable("CampaignFilterTemperatures");
            e.HasOne(f => f.Campaign).WithMany(c => c.FilterTemperatures)
                .HasForeignKey(f => f.CampaignId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(f => new { f.CampaignId, f.Temperature }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CampaignFilterTemperatures_Campaign_Temperature");
        });

        b.Entity<CampaignPromotion>(e =>
        {
            e.ToTable("CampaignPromotions");
            e.Property(promotion => promotion.Label).HasMaxLength(60).IsRequired();
            e.HasOne(promotion => promotion.Campaign).WithMany(campaign => campaign.Promotions)
                .HasForeignKey(promotion => promotion.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);
            // One row per label per campaign: re-saving replaces the set, never duplicates it.
            e.HasIndex(promotion => new { promotion.CampaignId, promotion.Label }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CampaignPromotions_Campaign_Label");
        });

        b.Entity<CampaignAudienceMember>(e =>
        {
            e.ToTable("CampaignAudience");
            e.HasOne(member => member.Campaign).WithMany(campaign => campaign.Audience)
                .HasForeignKey(member => member.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(member => member.Contact).WithMany().HasForeignKey(member => member.ContactId)
                .OnDelete(DeleteBehavior.Restrict);
            // One row per person per campaign: a campaign has exactly one channel, so (CampaignId, ContactId) is the key.
            e.HasIndex(member => new { member.CampaignId, member.ContactId }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CampaignAudience_Campaign_Contact");
            e.Property(member => member.ExcludedReason).HasConversion<string>().HasMaxLength(40);
            e.HasIndex(member => member.ContactId);
        });

        b.Entity<MessageLog>(e =>
        {
            // N-14: Kind decides which target a row names. A promo points at a campaign and never at a
            // deal; a payment reminder points at a deal and never at a campaign. Before this check the
            // two columns could disagree with Kind and no query could trust either of them.
            e.ToTable(table => table.HasCheckConstraint(
                "CK_MessageLogs_KindTarget",
                "([Kind] = N'Promo' AND [CampaignId] IS NOT NULL AND [DealId] IS NULL) OR " +
                "([Kind] = N'PaymentReminder' AND [DealId] IS NOT NULL AND [CampaignId] IS NULL)"));
            e.Property(log => log.Address).HasMaxLength(200).IsRequired();
            e.Property(log => log.Reason).HasMaxLength(200);
            e.Property(log => log.SentVia).HasMaxLength(40);
            e.HasOne(log => log.Campaign).WithMany().HasForeignKey(log => log.CampaignId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(log => log.Contact).WithMany().HasForeignKey(log => log.ContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Deal>().WithMany().HasForeignKey(log => log.DealId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(log => new { log.CampaignId, log.ContactId }).IsUnique().HasFilter("[CampaignId] IS NOT NULL");
            e.HasIndex(log => new { log.ContactId, log.QueuedAtUtc });
            e.HasIndex(log => new { log.Status, log.QueuedAtUtc });
        });

        b.Entity<ServiceCase>(e =>
        {
            e.Property(serviceCase => serviceCase.Summary).HasMaxLength(200).IsRequired();
            e.Property(serviceCase => serviceCase.Details).HasMaxLength(2000);
            e.Property(serviceCase => serviceCase.ResolutionNote).HasMaxLength(1000);
            e.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_ServiceCases_HasParty",
                    "([ContactId] IS NOT NULL OR [OwnerId] IS NOT NULL)");
                table.HasCheckConstraint(
                    "CK_ServiceCases_Rating",
                    "([Rating] IS NULL OR ([Kind] = N'Feedback' AND [Rating] BETWEEN 1 AND 5))");
            });
            e.HasIndex(serviceCase => serviceCase.Status);
            e.HasIndex(serviceCase => serviceCase.SubjectStaffId);
            e.HasIndex(serviceCase => serviceCase.AssignedToStaffId);
            e.HasIndex(serviceCase => serviceCase.RecordedByStaffId);
            e.HasIndex(serviceCase => serviceCase.ContactId);
            e.HasIndex(serviceCase => serviceCase.OwnerId);
            e.HasIndex(serviceCase => serviceCase.LeadId);
            e.HasIndex(serviceCase => serviceCase.ParcelId);
            e.HasIndex(serviceCase => serviceCase.DealId);
            e.HasIndex(serviceCase => serviceCase.ResolvedByStaffId);
            e.HasIndex(serviceCase => serviceCase.ArchivedByStaffId);
            e.HasIndex(serviceCase => serviceCase.BranchId);
            e.HasOne(serviceCase => serviceCase.Contact).WithMany()
                .HasForeignKey(serviceCase => serviceCase.ContactId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(serviceCase => serviceCase.Owner).WithMany()
                .HasForeignKey(serviceCase => serviceCase.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(serviceCase => serviceCase.Lead).WithMany()
                .HasForeignKey(serviceCase => serviceCase.LeadId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(serviceCase => serviceCase.Parcel).WithMany()
                .HasForeignKey(serviceCase => serviceCase.ParcelId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(serviceCase => serviceCase.Deal).WithMany()
                .HasForeignKey(serviceCase => serviceCase.DealId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(serviceCase => serviceCase.RecordedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(serviceCase => serviceCase.AssignedToStaffId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(serviceCase => serviceCase.SubjectStaffId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(serviceCase => serviceCase.ResolvedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(serviceCase => serviceCase.ArchivedByStaffId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Branch>().WithMany().HasForeignKey(serviceCase => serviceCase.BranchId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<OutboxEntry>(e =>
        {
            e.Property(o => o.TableName).HasMaxLength(100).IsRequired();
            e.HasIndex(o => o.CreatedAtUtc);
            e.HasIndex(o => o.ChangeId).IsUnique().HasDatabaseName("UX_Outbox_ChangeId");
        });

        // History is kept, so no cascading deletes anywhere.
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }

    private static void Base<T>(ModelBuilder b) where T : SyncEntity
    {
        var e = b.Entity<T>();
        e.HasQueryFilter(x => !x.IsDeleted);
        e.Property(x => x.Version).IsConcurrencyToken();
        e.Property(x => x.CreatedBy).HasMaxLength(100);
        e.Property(x => x.UpdatedBy).HasMaxLength(100);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Stamp();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Stamp();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>Fills audit fields, bumps Version, marks rows Pending for backup, and turns deletes into soft deletes.</summary>
    private void Stamp()
    {
        if (SuppressAudit) return;

        var now = _clock.UtcNow;
        var who = _user.UserName;

        foreach (var entry in ChangeTracker.Entries<SyncEntity>().ToList())
        {
            var e = entry.Entity;
            switch (entry.State)
            {
                case EntityState.Added:
                    e.CreatedAtUtc = now;
                    e.CreatedBy = who;
                    e.UpdatedAtUtc = now;
                    e.UpdatedBy = who;
                    e.SyncStatus = SyncStatus.Pending;
                    if (e is BaseEntity branchScoped)
                        branchScoped.BranchId ??= _user.BranchId;
                    break;

                case EntityState.Modified:
                    e.UpdatedAtUtc = now;
                    e.UpdatedBy = who;
                    e.Version++;
                    e.SyncStatus = SyncStatus.Pending;
                    break;

                case EntityState.Deleted:
                    entry.State = EntityState.Modified;
                    e.IsDeleted = true;
                    e.UpdatedAtUtc = now;
                    e.UpdatedBy = who;
                    e.Version++;
                    e.SyncStatus = SyncStatus.Pending;
                    break;
            }
        }
    }
}
