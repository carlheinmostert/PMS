using Bunit;
using PMS.Web.Layout;
using PMS.Web.Models;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Layout;

public class NavMenuTests : MudBlazorTestContext
{
    /// <summary>
    /// [N2] Employee role sees Dashboard and Goals, no Organisation or Admin
    /// </summary>
    [Fact]
    public void N2_EmployeeRole_SeesDashboardAndGoals_NoAdmin()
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

    /// <summary>
    /// [N2] Manager role sees Dashboard, Organisation, and Goals
    /// </summary>
    [Fact]
    public void N2_ManagerRole_SeesDashboardOrganisationAndGoals()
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

    /// <summary>
    /// [N2] HRAdmin role sees all sections including Administration
    /// </summary>
    [Fact]
    public void N2_HRAdminRole_SeesAllSections()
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

    /// <summary>
    /// [N2] Executive role sees Dashboard, Organisation, Goals, no Administration
    /// </summary>
    [Fact]
    public void N2_ExecutiveRole_SeesDashboardOrganisationGoals()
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
