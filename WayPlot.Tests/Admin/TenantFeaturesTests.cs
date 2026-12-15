using WayPlot.domain.Common;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Services.Admin.Admin;
using Xunit;
using WayPlot.domain.Common.Security;

namespace WayPlot.Tests.Admin;

/// <summary>
/// S13-adjacent regression for the lead-scoring wiring: a singleton service (LeadService) receives
/// its ITenantFeatures once, so a captured tier would freeze the Tier B flag for the whole process.
/// </summary>
public sealed class TenantFeaturesTests
{
    [Fact]
    public void A_session_bound_instance_follows_the_tier_set_after_it_was_created()
    {
        var user = new SettableUser();
        var features = new TenantFeatures(user);

        Assert.False(features.BusinessIntelligence);
        Assert.False(features.Branching);

        user.Tier = Tier.B;
        Assert.True(features.BusinessIntelligence);
        Assert.False(features.Branching);

        user.Tier = Tier.C;
        Assert.True(features.Branching);
    }

    [Fact]
    public void A_fixed_tier_instance_still_answers_from_that_tier()
    {
        Assert.False(new TenantFeatures(Tier.A).BusinessIntelligence);
        Assert.True(new TenantFeatures(Tier.B).BusinessIntelligence);
        Assert.True(new TenantFeatures(Tier.C).Actions);
    }

    private sealed class SettableUser : ICurrentUser
    {
        public Guid? UserId { get; set; }
        public string UserName { get; set; } = "admin.b";
        public Guid? TenantId { get; set; }
        public Guid? BranchId { get; set; }
        public string Role { get; set; } = Roles.TenantAdmin;
        public Tier? Tier { get; set; }
        public bool IsAuthenticated { get; set; } = true;
        public bool ReadOnly { get; set; }
        public bool IsSystemOperation { get; set; }
    }
}
