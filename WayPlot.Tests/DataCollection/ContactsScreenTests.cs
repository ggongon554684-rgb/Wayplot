using WayPlot.domain.Common;
using WayPlot.UI;
using Xunit;
using WayPlot.domain.Common.Security;
using WayPlot.domain.Contracts.Admin.Admin;
using WayPlot.Presenters.Shared.DataCollection;
using WayPlot.UI.Layout;
using WayPlot.UI.Presentation;

namespace WayPlot.Tests.DataCollection;

/// <summary>Headless Contacts logic: final overlay state and the no-role-literal permission flag.</summary>
public sealed class ContactsScreenTests
{
    [Theory]
    [InlineData(0, ViewState.Empty)]
    [InlineData(1, ViewState.Content)]
    [InlineData(200, ViewState.Content)]
    public void Contacts_final_state_is_empty_only_for_zero_rows(int count, ViewState expected) =>
        Assert.Equal(expected, ContactsListState.ForPeople(count));

    [Fact]
    public void Only_agent_staff_are_assignable()
    {
        var agent = new StaffListItem(Guid.NewGuid(), "ana.a", "Ana", Roles.Agent, null, true, 0, 0);
        var admin = new StaffListItem(Guid.NewGuid(), "admin.a", "Admin", Roles.TenantAdmin, null, true, 0, 0);

        Assert.True(ContactsPresenter.IsAssignableAgentRole(agent.Role));
        Assert.False(ContactsPresenter.IsAssignableAgentRole(admin.Role));
    }
}
