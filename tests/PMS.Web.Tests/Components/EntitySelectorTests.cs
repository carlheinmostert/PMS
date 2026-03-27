using Bunit;
using PMS.Web.Components;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Components;

public class EntitySelectorTests : MudBlazorTestContext
{
    private record TestEntity(Guid Id, string Name, string Detail);

    /// <summary>
    /// [FC1] ReadOnly with value shows display text
    /// </summary>
    [Fact]
    public void FC1_ReadOnly_WithValue_ShowsDisplayText()
    {
        var id = Guid.NewGuid();

        var cut = Render<EntitySelector<TestEntity>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.Value, id)
            .Add(x => x.Label, "Manager")
            .Add(x => x.InitialDisplayText, "Alice Smith"));

        Assert.Contains("Manager", cut.Markup);
        Assert.Contains("Alice Smith", cut.Markup);
        // Should show field-value div, not MudAutocomplete
        Assert.Contains("field-value", cut.Markup);
    }

    /// <summary>
    /// [FC1] ReadOnly with no value shows dash
    /// </summary>
    [Fact]
    public void FC1_ReadOnly_NoValue_ShowsDash()
    {
        var cut = Render<EntitySelector<TestEntity>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.Value, (Guid?)null)
            .Add(x => x.Label, "Manager"));

        Assert.Contains("--", cut.Markup);
    }

    /// <summary>
    /// [FC3] ReadOnly with SageLabel shows Synced from Sage
    /// </summary>
    [Fact]
    public void FC3_ReadOnly_WithSageLabel_ShowsSyncedFromSage()
    {
        var id = Guid.NewGuid();

        var cut = Render<EntitySelector<TestEntity>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.Value, id)
            .Add(x => x.SageLabel, true)
            .Add(x => x.InitialDisplayText, "Alice Smith")
            .Add(x => x.Label, "Manager"));

        Assert.Contains("sage-label", cut.Markup);
        Assert.Contains("Synced from Sage", cut.Markup);
    }

    /// <summary>
    /// [FC2] Not read-only renders MudAutocomplete
    /// </summary>
    [Fact]
    public void FC2_NotReadOnly_RendersMudAutocomplete()
    {
        var cut = Render<EntitySelector<TestEntity>>(p => p
            .Add(x => x.ReadOnly, false)
            .Add(x => x.Label, "Manager")
            .Add(x => x.SearchFunc, (string s) => Task.FromResult<IEnumerable<TestEntity>>([])));

        // Not read-only: should NOT contain field-value div (that's read-only mode)
        // Should contain the autocomplete input area
        Assert.DoesNotContain("field-value", cut.Markup);
        // MudAutocomplete renders an input element
        Assert.Contains("input", cut.Markup.ToLower());
    }

    /// <summary>
    /// [FC3] ShowOverrideWarning renders amber tooltip
    /// </summary>
    [Fact]
    public void FC3_ShowOverrideWarning_RendersAmberTooltip()
    {
        var cut = Render<EntitySelector<TestEntity>>(p => p
            .Add(x => x.ReadOnly, false)
            .Add(x => x.ShowOverrideWarning, true)
            .Add(x => x.Label, "Manager")
            .Add(x => x.SearchFunc, (string s) => Task.FromResult<IEnumerable<TestEntity>>([])));

        // Should render the amber override warning icon
        Assert.Contains("#d97706", cut.Markup);
    }

    /// <summary>
    /// [INTERNAL] EntitySelector Clear resets value to null
    /// </summary>
    [Fact]
    public async Task Clear_SetsValueToNull()
    {
        Guid? changedValue = Guid.NewGuid();

        var cut = Render<EntitySelector<TestEntity>>(p => p
            .Add(x => x.ReadOnly, false)
            .Add(x => x.Value, changedValue)
            .Add(x => x.Label, "Manager")
            .Add(x => x.ValueChanged, (Guid? v) => changedValue = v)
            .Add(x => x.SearchFunc, (string s) => Task.FromResult<IEnumerable<TestEntity>>([])));

        await cut.InvokeAsync(() => cut.Instance.Clear());

        Assert.Null(changedValue);
    }
}
