using Bunit;
using Microsoft.AspNetCore.Components;
using PMS.Web.Components;
using PMS.Web.Tests.Helpers;

namespace PMS.Web.Tests.Components;

public class ClickToEditFieldTests : MudBlazorTestContext
{
    /// <summary>
    /// [CE10] ReadOnly renders bold text, no pencil icon
    /// </summary>
    [Fact]
    public void CE10_ReadOnly_RendersBoldText_NoPencil()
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

    /// <summary>
    /// [CE3] Not read-only shows editable span with pencil
    /// </summary>
    [Fact]
    public void CE3_NotReadOnly_ShowsEditableSpanWithPencil()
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

    /// <summary>
    /// [CE4] IsEditing renders edit template and cancel button
    /// </summary>
    [Fact]
    public void CE4_IsEditing_RendersEditTemplateAndCancelButton()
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

    /// <summary>
    /// [CE5] Cancel reverts value and fires ValueChanged
    /// </summary>
    [Fact]
    public void CE5_Cancel_RevertsValueAndFiresValueChanged()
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

    /// <summary>
    /// [CE7] IsDirty true when value changed from original
    /// </summary>
    [Fact]
    public void CE7_IsDirty_TrueWhenValueChanged()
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

    /// <summary>
    /// [CE7] IsDirty false after MarkSaved
    /// </summary>
    [Fact]
    public void CE7_IsDirty_FalseAfterMarkSaved()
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

    /// <summary>
    /// [CE7] Dirty indicator shown when dirty
    /// </summary>
    [Fact]
    public void CE7_DirtyIndicator_ShownWhenDirty()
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

    /// <summary>
    /// [CE11] ReadOnly with NavigateUrl renders anchor link
    /// </summary>
    [Fact]
    public void CE11_ReadOnly_WithNavigateUrl_RendersAnchorLink()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.NavigateUrl, "/employees/123")
            .Add(x => x.DisplayText, "Alice Smith"));

        var link = cut.Find("a");
        Assert.Equal("/employees/123", link.GetAttribute("href"));
        Assert.Contains("Alice Smith", link.TextContent);
    }

    /// <summary>
    /// [CE12] PlaceholderText shown in placeholder span
    /// </summary>
    [Fact]
    public void CE12_PlaceholderText_ShownInPlaceholderSpan()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, false)
            .Add(x => x.IsEditing, false)
            .Add(x => x.PlaceholderText, "Click to set")
            .Add(x => x.DisplayText, "Click to set"));

        var placeholder = cut.Find(".cte-placeholder");
        Assert.Contains("Click to set", placeholder.TextContent);
    }

    /// <summary>
    /// [CE9] ShowSageTooltip renders amber icon
    /// </summary>
    [Fact]
    public void CE9_ShowSageTooltip_RendersAmberIcon()
    {
        var cut = Render<ClickToEditField<string>>(p => p
            .Add(x => x.ReadOnly, true)
            .Add(x => x.ShowSageTooltip, true)
            .Add(x => x.DisplayText, "Some Value"));

        // MudTooltip and MudIcon should be rendered - check for amber color
        Assert.Contains("#d97706", cut.Markup);
    }

    /// <summary>
    /// [INTERNAL] HideCancel parameter hides cancel button
    /// </summary>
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
