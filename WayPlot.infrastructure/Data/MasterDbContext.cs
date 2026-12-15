using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WayPlot.domain.Common;
using WayPlot.domain.Master;
using WayPlot.infrastructure.Identity;

namespace WayPlot.infrastructure.Data;

/// <summary>The Master database: logins, tenants, plans and subscriptions. Platform staff see only this, never tenant data.</summary>
public class MasterDbContext(DbContextOptions<MasterDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Plan> Plans => Set<Plan>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<TenantRegistration> TenantRegistrations => Set<TenantRegistration>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        c.Properties<decimal>().HavePrecision(18, 2);
        c.Properties<Tier>().HaveConversion<string>().HaveMaxLength(10);
        c.Properties<TenantStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<SubscriptionStatus>().HaveConversion<string>().HaveMaxLength(30);
        c.Properties<TenantRegistrationStatus>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Plan>(e =>
        {
            e.Property(p => p.Name).HasMaxLength(50).IsRequired();
            // Plan names are unique, so two plans can never share a display name.
            e.HasIndex(p => p.Name).IsUnique();
        });

        b.Entity<Tenant>(e =>
        {
            e.Property(t => t.Name).HasMaxLength(120).IsRequired();
            e.Property(t => t.ServerName).HasMaxLength(200).IsRequired();
            e.Property(t => t.DatabaseName).HasMaxLength(128).IsRequired();
            e.HasIndex(t => t.DatabaseName).IsUnique();
        });

        b.Entity<Subscription>(e =>
        {
            e.Property(s => s.PaymentReference).HasMaxLength(100);
            e.HasOne(s => s.Tenant).WithMany().HasForeignKey(s => s.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(s => s.Plan).WithMany().HasForeignKey(s => s.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.Property(s => s.SuspendedReason).HasMaxLength(500);
            // Keep the non-unique TenantId index for history queries (Replaced/Suspended rows),
            // and add the filtered unique index so the migration is strictly additive.
            e.HasIndex(s => s.TenantId, "IX_Subscriptions_TenantId");
            // At most one Active subscription per tenant; a closed row keeps its place as Replaced.
            e.HasIndex(s => s.TenantId, "UX_Subscriptions_OneActivePerTenant")
                .IsUnique()
                .HasFilter("[Status] = N'Active'");
        });

        b.Entity<TenantRegistration>(e =>
        {
            e.Property(r => r.BusinessName).HasMaxLength(120).IsRequired();
            e.Property(r => r.ContactName).HasMaxLength(120).IsRequired();
            e.Property(r => r.Email).HasMaxLength(200).IsRequired();
            e.Property(r => r.Phone).HasMaxLength(30).IsRequired();
            e.Property(r => r.PaymentReference).HasMaxLength(100).IsRequired();
            e.Property(r => r.PaymentProofFileName).HasMaxLength(200);
            e.Property(r => r.PaymentProofContentType).HasMaxLength(100);
            e.Property(r => r.RejectionReason).HasMaxLength(500);
            e.Property(r => r.ProvisioningNote).HasMaxLength(500);
            e.HasIndex(r => new { r.Status, r.SubmittedAtUtc });
            e.HasIndex(r => r.Email);
            // At most one Pending registration per normalized email address.
            e.HasIndex(r => r.Email, "UX_TenantRegistrations_PendingEmail")
                .IsUnique()
                .HasFilter("[Status] = N'Pending'");
            // One registration links to at most one Tenant row.
            e.HasIndex(r => r.TenantId, "UX_TenantRegistrations_TenantId")
                .IsUnique()
                .HasFilter("[TenantId] IS NOT NULL");
            e.HasIndex(r => r.ReviewedByUserId);
            e.HasOne(r => r.Plan).WithMany().HasForeignKey(r => r.PlanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.Tenant).WithMany().HasForeignKey(r => r.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(r => r.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<AppUser>(e =>
        {
            e.Property(u => u.DisplayName).HasMaxLength(120);
            e.HasIndex(u => u.TenantId);
            e.HasOne<Tenant>().WithMany().HasForeignKey(u => u.TenantId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
