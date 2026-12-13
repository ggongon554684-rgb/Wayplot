using WayPlot.domain.Common;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Entities;
using WayPlot.domain.Interfaces;
using WayPlot.domain.Master;
using WayPlot.Presenters.Shared.BusinessIntelligence;
using WayPlot.Views.Shared.BusinessIntelligence;
using Xunit;

namespace WayPlot.Tests.BusinessIntelligence;

/// <summary>
/// LIVE-FIX L3. "Create campaign from this" follows the campaign write rule: the screen needs a
/// Campaigns screen to open, and the role must be allowed to draft a campaign
/// (TenantAccessPolicy.CanOperationalWork, the same flag CampaignService checks).
/// </summary>
public sealed class BiCampaignButtonTests
{
    [Theory]
    [InlineData(true, true, true)]    // an Agent on a workspace with Campaigns
    [InlineData(true, false, false)]  // a Tenant Admin: reviews campaigns, never drafts one
    [InlineData(false, true, false)]  // no Campaigns screen, so no hand-off
    [InlineData(false, false, false)]
    public void The_campaign_hand_off_needs_both_the_screen_and_the_write_rule(
        bool hasCampaignsScreen, bool canOperationalWork, bool expected)
    {
        Assert.Equal(expected,
            BusinessIntelligencePresenter.CanOfferCreateCampaign(hasCampaignsScreen, canOperationalWork));
    }

    [Fact]
    public void The_policy_gives_a_tenant_admin_no_button_and_an_agent_a_button()
    {
        Assert.False(BusinessIntelligencePresenter.CanOfferCreateCampaign(
            hasCampaignsScreen: true,
            new TenantAccessPolicy(new StubUser(Roles.TenantAdmin)).CanOperationalWork));
        Assert.False(BusinessIntelligencePresenter.CanOfferCreateCampaign(
            hasCampaignsScreen: true,
            new TenantAccessPolicy(new StubUser(Roles.BranchManager)).CanOperationalWork));
        Assert.True(BusinessIntelligencePresenter.CanOfferCreateCampaign(
            hasCampaignsScreen: true,
            new TenantAccessPolicy(new StubUser(Roles.Agent)).CanOperationalWork));
        Assert.True(BusinessIntelligencePresenter.CanOfferCreateCampaign(
            hasCampaignsScreen: true,
            new TenantAccessPolicy(new StubUser(Roles.Agent) { SystemOperation = true }).CanOperationalWork));
    }

    [Fact]
    public void The_dashboard_view_hides_the_button_for_a_tenant_admin()
    {
        using var view = new BusinessIntelligenceView();
        view.CreateCampaignRequested = _ => { };

        view.CanCreateCampaign = new TenantAccessPolicy(new StubUser(Roles.TenantAdmin)).CanOperationalWork;
        Assert.False(view.OffersCreateCampaign);

        view.CanCreateCampaign = new TenantAccessPolicy(new StubUser(Roles.Agent)).CanOperationalWork;
        Assert.True(view.OffersCreateCampaign);

        // No Campaigns screen in the workspace: the hand-off does not exist at all.
        view.CreateCampaignRequested = null;
        Assert.False(view.OffersCreateCampaign);
    }

    private sealed class StubUser(string role) : ICurrentUser
    {
        public bool SystemOperation { get; init; }
        public Guid? UserId => Guid.NewGuid();
        public string UserName => "user.test";
        public Guid? TenantId => Guid.NewGuid();
        public Guid? BranchId => null;
        public string Role => role;
        public Tier? Tier => WayPlot.domain.Common.Tier.B;
        public bool IsAuthenticated => true;
        public bool ReadOnly => false;
        public bool IsSystemOperation => SystemOperation;
    }
}
