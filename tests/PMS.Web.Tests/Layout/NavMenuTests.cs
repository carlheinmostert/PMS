using Bunit;
using PMS.Web.Layout;
using PMS.Web.Models;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Layout;

public class NavMenuTests : MudBlazorTestContext
{
    [Fact]
    public void EmployeeRole_SeesDashboardAndGoals_NoOrganisationNoAdmin()
    {
        var cut = Render<NavMenu>(p => p
            .Add(x => x.UserRole, UserRole.Employee));

        var markup = cut.Markup;

        Assert.Contains("Dashboard", markup);
        Assert.Contains("Goals", markup);
        // Employee should NOT see Organisation or Administration
        Assert.DoesNotContain("Organisation", markup);
        Assert.DoesNotContain("Organogram", markup);
        Assert.DoesNotContain("Directory", markup);
        Assert.DoesNotContain("Administration", markup);
        Assert.DoesNotContain("Data Sync", markup);
    }

    [Fact]
    public void ManagerRole_SeesDashboardOrganisationAndGoals()
    {
        var cut = Render<NavMenu>(p => p
            .Add(x => x.UserRole, UserRole.Manager));

        var markup = cut.Markup;

        Assert.Contains("Dashboard", markup);
        Assert.Contains("Organisation", markup);
        Assert.Contains("Organogram", markup);
        Assert.Contains("Directory", markup);
        Assert.Contains("Goals", markup);
        // Manager should NOT see Administration
        Assert.DoesNotContain("Administration", markup);
        Assert.DoesNotContain("Data Sync", markup);
    }

    [Fact]
    public void HRAdminRole_SeesAllSectionsIncludingAdministration()
    {
        var cut = Render<NavMenu>(p => p
            .Add(x => x.UserRole, UserRole.HRAdmin));

        var markup = cut.Markup;

        Assert.Contains("Dashboard", markup);
        Assert.Contains("Organisation", markup);
        Assert.Contains("Organogram", markup);
        Assert.Contains("Directory", markup);
        Assert.Contains("Goals", markup);
        Assert.Contains("Administration", markup);
        Assert.Contains("Data Sync", markup);
    }

    [Fact]
    public void ExecutiveRole_SeesDashboardOrganisationGoals_NoAdministration()
    {
        var cut = Render<NavMenu>(p => p
            .Add(x => x.UserRole, UserRole.Executive));

        var markup = cut.Markup;

        Assert.Contains("Dashboard", markup);
        Assert.Contains("Organisation", markup);
        Assert.Contains("Goals", markup);
        // Executive should NOT see Administration
        Assert.DoesNotContain("Administration", markup);
        Assert.DoesNotContain("Data Sync", markup);
    }
}
