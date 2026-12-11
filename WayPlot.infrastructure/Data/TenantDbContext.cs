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
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<OutboxEntry> Outbox => Set<OutboxEntry>();
    public DbSet<Owner> Owners => Set<Owner>();
    public DbSet<Parcel> Parcels => Set<Parcel>();
    public DbSet<ParcelPhoto> ParcelPhotos => Set<ParcelPhoto>();
    public DbSet<ParcelPhotoData> ParcelPhotoData => Set<ParcelPhotoData>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<DuplicateInquiry> DuplicateInquiries => Set<DuplicateInquiry>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Interaction> Interactions => Set<Interaction>();
    public DbSet<StageHistory> StageHistories => Set<StageHistory>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Commission> Commissions => Set<Commission>();
    public DbSet<ReferralBonus> ReferralBonuses => Set<ReferralBonus>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentData> DocumentData => Set<DocumentData>();
    public DbSet<LandownerPayout> LandownerPayouts => Set<LandownerPayout>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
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
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Soft-delete filter and the Version concurrency token on every syncable table.
        Base<Staff>(b); Base<Branch>(b); Base<Setting>(b); Base<Owner>(b); Base<Parcel>(b); Base<ParcelPhoto>(b); Base<ParcelPhotoData>(b);
        Base<Contact>(b); Base<DuplicateInquiry>(b); Base<Lead>(b); Base<Interaction>(b); Base<StageHistory>(b); Base<Deal>(b);
        Base<Payment>(b); Base<Commission>(b); Base<ReferralBonus>(b); Base<Document>(b); Base<DocumentData>(b);
        Base<LandownerPayout>(b); Base<Campaign>(b); Base<CampaignAudienceMember>(b);
        Base<CampaignPromotion>(b); Base<MessageLog>(b); Base<ServiceCase>(b);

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

        b.Entity<Setting>(e =>
        {
            e.Property(s => s.Key).HasMaxLength(100).IsRequired();
            e.HasIndex(s => s.Key).IsUnique();
        });

        b.Entity<Parcel>(e =>
        {
            e.Property(p => p.Label).HasMaxLength(60).IsRequired();
            e.HasIndex(p => p.Label).IsUnique().HasFilter("[IsDeleted] = 0").HasDatabaseName("UX_Parcel_Label");
            e.HasIndex(p => p.AssignedStaffId);
            e.HasOne<Staff>().WithMany().HasForeignKey(p => p.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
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
            e.HasOne<Staff>().WithMany().HasForeignKey(c => c.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(c => c.ReferrerStaffId).OnDelete(DeleteBehavior.Restrict);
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
            e.HasIndex(l => new { l.Id, l.ContactId, l.ParcelId }).IsUnique()
                .HasDatabaseName("UX_Lead_Id_ContactId_ParcelId");
            e.HasOne<Staff>().WithMany().HasForeignKey(l => l.AssignedStaffId).OnDelete(DeleteBehavior.Restrict);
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
            e.HasIndex(d => d.ParcelId).IsUnique()
                .HasFilter("[IsActive] = 1 AND [IsDeleted] = 0")
                .HasDatabaseName("UX_Deal_OneActivePerParcel");
            e.HasOne<Staff>().WithMany().HasForeignKey(d => d.AgentStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(d => d.ConfirmedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(d => d.TerminatedByStaffId);
            e.HasOne<Staff>().WithMany().HasForeignKey(d => d.TerminatedByStaffId).OnDelete(DeleteBehavior.Restrict);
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
            e.HasIndex(commission => commission.RecipientStaffId);
            e.HasOne<Staff>().WithMany().HasForeignKey(commission => commission.RecipientStaffId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<ReferralBonus>(e =>
            e.HasOne<Staff>().WithMany().HasForeignKey(bonus => bonus.ReferrerStaffId).OnDelete(DeleteBehavior.Restrict));

        b.Entity<Document>(e =>
        {
            e.ToTable(table => table.HasCheckConstraint(
                "CK_Documents_ExactlyOneTarget",
                "([DealId] IS NOT NULL AND [ParcelId] IS NULL) OR ([DealId] IS NULL AND [ParcelId] IS NOT NULL)"));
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
            e.Property(campaign => campaign.AudienceJson).HasMaxLength(2000).IsRequired();
            e.Property(campaign => campaign.ReviewNote).HasMaxLength(500);
            e.Property(campaign => campaign.Reason).HasMaxLength(500).IsRequired();
            e.Property(campaign => campaign.OriginKpiKey).HasMaxLength(60);
            e.Property(campaign => campaign.OriginRowKey).HasMaxLength(200);
            e.Property(campaign => campaign.DeletionNote).HasMaxLength(500);
            // Campaign redesign: a goal the dashboard can measure, the audit baseline, the audience
            // filter BI suggested, and the numbers shown when the campaign was deleted.
            // Enums are stored as text, never as numbers, so a stored value keeps its meaning.
            e.Property(campaign => campaign.GoalMetric).HasConversion<string>().HasMaxLength(40);
            e.Property(campaign => campaign.GoalTarget).HasPrecision(18, 2);
            e.Property(campaign => campaign.BaselineMeasure).HasPrecision(18, 2);
            e.Property(campaign => campaign.BaselineSnapshot).HasMaxLength(1000);
            e.Property(campaign => campaign.MetricsSnapshotAtDelete).HasMaxLength(500);
            e.HasIndex(campaign => new { campaign.GoalMetric, campaign.MarkedSentAtUtc });
            e.HasIndex(campaign => new { campaign.Status, campaign.UpdatedAtUtc });
            e.HasIndex(campaign => campaign.CreatedByStaffId);
            // The dashboard reads deleted campaigns by reason, so that column is indexed.
            e.HasIndex(campaign => new { campaign.DeletionReason, campaign.DeletedAtUtc });
            e.HasOne<Staff>().WithMany().HasForeignKey(campaign => campaign.CreatedByStaffId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<Staff>().WithMany().HasForeignKey(campaign => campaign.DeletedByStaffId).OnDelete(DeleteBehavior.Restrict);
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
            e.HasOne(member => member.Campaign).WithMany().HasForeignKey(member => member.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(member => member.Contact).WithMany().HasForeignKey(member => member.ContactId)
                .OnDelete(DeleteBehavior.Restrict);
            // One row per person per channel per campaign: re-choosing the audience replaces, never duplicates.
            e.HasIndex(member => new { member.CampaignId, member.ContactId, member.Channel }).IsUnique()
                .HasFilter("[IsDeleted] = 0")
                .HasDatabaseName("UX_CampaignAudience_Campaign_Contact_Channel");
            // Campaign redesign: one row per person per campaign. A campaign has exactly one channel,
            // so the person is the key. The older index stays, so no earlier migration is undone.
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
        });

        b.Entity<OutboxEntry>(e =>
        {
            e.Property(o => o.TableName).HasMaxLength(100).IsRequired();
            e.HasIndex(o => o.CreatedAtUtc);
        });

        // History is kept, so no cascading deletes anywhere.
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }

    private static void Base<T>(ModelBuilder b) where T : BaseEntity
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

        foreach (var entry in ChangeTracker.Entries<BaseEntity>().ToList())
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
                    e.BranchId ??= _user.BranchId;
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
