using Bunit;
using Microsoft.AspNetCore.Components;
using PMS.Web.Components;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Components;

public class ClickToEditFieldTests : MudBlazorTestContext
{
    [Fact]
    public void ReadOnly_RendersBoldText_NoPencil()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.DisplayText, "Alice Smith"));

        // Should render a bold span, not cte-editable
        Assert.DoesNotContain("cte-editable", cut.Markup);
        Assert.DoesNotContain("cte-pencil", cut.Markup);
        Assert.Contains("font-weight:600", cut.Markup);
        Assert.Contains("Alice Smith", cut.Markup);
    }

    [Fact]
    public void NotReadOnly_NotEditing_ShowsEditableSpanWithPencil()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Click me"));

        var editable = cut.Find(".cte-editable");
        Assert.NotNull(editable);
        Assert.Contains("Click me", editable.TextContent);

        var pencil = cut.Find(".cte-pencil");
        Assert.NotNull(pencil);
    }

    [Fact]
    public void IsEditing_RendersEditTemplateAndCancelButton()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.IsEditing, true)
            .Add(x => x.EditTemplate, (RenderFragment)(b =>
            {
                b.OpenElement(0, "input");
                b.AddAttribute(1, "class", "test-edit-input");
                b.CloseElement();
            })));

        Assert.Contains("cte-editing", cut.Markup);
        cut.Find(".test-edit-input"); // edit template rendered
        cut.Find(".cte-cancel"); // cancel button present
    }

    [Fact]
    public void Cancel_RevertsValueAndFiresValueChanged()
    {
        var changedValue = (string?)null;
        var editingState = true;

        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.IsEditing, true)
            .Add(x => x.ValueChanged, (string? v) => changedValue = v)
            .Add(x => x.IsEditingChanged, (bool v) => editingState = v)
            .Add(x => x.EditTemplate, (RenderFragment)(b =>
            {
                b.AddContent(0, "editing");
            })));

        // Re-render with modified value (simulating parent changing the value)
        cut.Render(p => p
            .Add(x => x.Value, "Modified")
            .Add(x => x.IsEditing, true)
            .Add(x => x.ValueChanged, (string? v) => changedValue = v)
            .Add(x => x.IsEditingChanged, (bool v) => editingState = v)
            .Add(x => x.EditTemplate, (RenderFragment)(b =>
            {
                b.AddContent(0, "editing");
            })));

        var cancelBtn = cut.Find(".cte-cancel");
        cancelBtn.Click();

        Assert.Equal("Original", changedValue);
        Assert.False(editingState);
    }

    [Fact]
    public void IsDirty_TrueWhenValueChangedFromOriginal()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Original"));

        // Initially not dirty
        Assert.DoesNotContain("cte-dirty", cut.Markup);

        // Change value
        cut.Render(p => p
            .Add(x => x.Value, "Changed")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Changed"));

        Assert.Contains("cte-dirty", cut.Markup);
    }

    [Fact]
    public void IsDirty_FalseAfterMarkSaved()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Original"));

        // Change value to make dirty
        cut.Render(p => p
            .Add(x => x.Value, "Changed")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Changed"));

        Assert.Contains("cte-dirty", cut.Markup);

        // Mark saved then re-render to update markup
        cut.Instance.MarkSaved();
        cut.Render(p => p
            .Add(x => x.Value, "Changed")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Changed"));

        Assert.DoesNotContain("cte-dirty", cut.Markup);
    }

    [Fact]
    public void DirtyIndicator_ShownWhenDirty()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.Value, "Original")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Original"));

        // Make dirty
        cut.Render(p => p
            .Add(x => x.Value, "Changed")
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.DisplayText, "Changed"));

        var dirty = cut.Find(".cte-dirty");
        Assert.Contains("Modified", dirty.GetAttribute("title")!);
    }

    [Fact]
    public void ReadOnly_WithNavigateUrl_RendersAnchorLink()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.NavigateUrl, "/employees/123")
            .Add(x => x.DisplayText, "Alice Smith"));

        var link = cut.Find("a");
        Assert.Equal("/employees/123", link.GetAttribute("href"));
        Assert.Contains("Alice Smith", link.TextContent);
    }

    [Fact]
    public void PlaceholderText_ShownInPlaceholderSpan()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.PlaceholderText, "Click to set")
            .Add(x => x.DisplayText, "Click to set"));

        var placeholder = cut.Find(".cte-placeholder");
        Assert.Contains("Click to set", placeholder.TextContent);
    }

    [Fact]
    public void ShowSageTooltip_RendersAmberIcon()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.ShowSageTooltip, true)
            .Add(x => x.DisplayText, "Some Value"));

        // MudTooltip and MudIcon should be rendered - check for amber color
        Assert.Contains("#d97706", cut.Markup);
    }

    [Fact]
    public void HideCancel_HidesCancelButtonInEditingMode()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.IsEditing, true)
            .Add(x => x.HideCancel, true)
            .Add(x => x.EditTemplate, (RenderFragment)(b =>
            {
                b.AddContent(0, "editing");
            })));

        Assert.Contains("cte-editing", cut.Markup);
        Assert.DoesNotContain("cte-cancel", cut.Markup);
    }
}
