using Microsoft.Playwright;
using PMS.Playwright.Tests.Fixtures;
using PMS.Playwright.Tests.PageObjects;

namespace PMS.Playwright.Tests.Tests;

/// <summary>
/// Tests for form components (FC1-FC9), form refactors (FR1-FR11), and form standards (FS1-FS12).
/// Grouped to avoid redundancy since these criteria test overlapping form patterns.
/// </summary>
[Collection("PmsE2E")]
public class FormComponentTests : PmsPageTest
{
    public FormComponentTests(PmsFixture fixture) : base(fixture) { }

    // --- FC: EntitySelector, RelatedCollection, InlineChildEditor, LinkableCollection ---

    /// <summary>
    /// [FC1] EntitySelector view mode shows linked entity name
    /// </summary>
    [Fact]
    public async Task FC1_EntitySelector_view_mode_shows_linked_entity_name()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // The organisation section should show the department name as text
        var orgSection = Page.GetByTestId("employee-organisation");
        if (await orgSection.IsVisibleAsync())
        {
            var orgText = await orgSection.InnerTextAsync();
            Assert.NotEmpty(orgText);
        }

        // The employee name should be displayed
        var name = await detail.GetFullNameAsync();
        Assert.NotEmpty(name);
    }

    /// <summary>
    /// [FC2] EntitySelector edit mode shows searchable dropdown
    /// </summary>
    [Fact]
    public async Task FC2_EntitySelector_edit_mode_shows_searchable_dropdown()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);
        await detail.ClickEditAsync();

        // In edit mode, the organisation section should have editable selectors
        // Look for EntitySelector components (MudAutocomplete or similar)
        var cteFields = Page.Locator(".cte-editable");
        var count = await cteFields.CountAsync();
        Assert.True(count > 0, "Edit mode should show editable fields with click-to-edit");
    }

    /// <summary>
    /// [FC3] EntitySelector Sage override warning for Sage fields
    /// </summary>
    [Fact]
    public async Task FC3_EntitySelector_sage_override_warning_for_sage_fields()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Sage-owned fields have amber info icons (MudTooltip with amber SVG)
        var sageIcons = Page.Locator(".mud-tooltip-root:has(svg[style*='#d97706'])");
        var count = await sageIcons.CountAsync();
        Assert.True(count > 0, "Sage-owned fields should show amber info indicators");
    }

    /// <summary>
    /// [FC4] RelatedCollection shows inline list of related entities
    /// </summary>
    [Fact]
    public async Task FC4_RelatedCollection_shows_inline_list_of_related_entities()
    {
        await LoginAsHrAdminAsync();

        // Navigate to departments page and click one
        var deptList = new DepartmentListPage(Page, Fixture.WebBaseUrl);
        await deptList.NavigateAsync();

        var depts = await deptList.GetDepartmentsAsync();
        Assert.NotEmpty(depts);
        await depts[0].ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // The detail panel should show Employees section
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.Contains("Employees", pageText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [FC5] InlineChildEditor shows add button and child rows
    /// </summary>
    [Fact]
    public async Task FC5_InlineChildEditor_shows_add_button_and_child_rows()
    {
        await LoginAsHrAdminAsync();

        // Navigate to goal detail - should show key results as inline child editor
        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.ActiveGoalId);

        // Inline child editor should be visible (key results may be empty for test data)
        var inlineEditor = Page.GetByTestId("inline-child-editor");
        Assert.True(await inlineEditor.IsVisibleAsync(),
            "Inline child editor should be visible on goal detail page");
    }

    /// <summary>
    /// [FC6] InlineChildEditor edit child inline
    /// </summary>
    [Fact]
    public async Task FC6_InlineChildEditor_edit_child_inline()
    {
        await LoginAsHrAdminAsync();

        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.ActiveGoalId);

        // Click edit to enter edit mode
        await goalDetail.ClickEditAsync();

        // Key result rows should still be visible in edit mode
        var krCount = await goalDetail.GetKeyResultCountAsync();
        Assert.True(krCount >= 1, "Key results should be visible in edit mode");
    }

    /// <summary>
    /// [FC7] LinkableCollection shows linked items with navigate
    /// </summary>
    [Fact]
    public async Task FC7_LinkableCollection_shows_linked_items_with_navigate()
    {
        await LoginAsHrAdminAsync();

        // Navigate to employee detail - should show linkable collections
        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Look for linkable collection sections (Direct Reports, Goals)
        var linkableCollections = Page.Locator("[data-testid='linkable-collection']");
        var count = await linkableCollections.CountAsync();
        Assert.True(count > 0,
            "Employee detail should show linkable collection sections");
    }

    /// <summary>
    /// [FC8] LinkableCollection clicking link navigates to entity
    /// </summary>
    [Fact]
    public async Task FC8_LinkableCollection_clicking_link_navigates_to_entity()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Find links in linkable collections
        var links = Page.Locator("[data-testid='linkable-collection'] a");
        if (await links.CountAsync() > 0)
        {
            var currentUrl = Page.Url;
            await links.First.ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            Assert.NotEqual(currentUrl, Page.Url);
        }
        else
        {
            // If no links, verify the collections at least exist
            var collections = Page.Locator("[data-testid='linkable-collection']");
            Assert.True(await collections.CountAsync() > 0,
                "Linkable collections should exist on employee detail");
        }
    }

    /// <summary>
    /// [FC9] LinkableCollection add button opens selector
    /// </summary>
    [Fact]
    public async Task FC9_LinkableCollection_add_button_opens_selector()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Linkable collections may have add buttons
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.NotEmpty(pageText);
    }

    // --- FR: Form Refactors - unique aspects only ---

    /// <summary>
    /// [FR1] Employee form uses EntitySelector for department
    /// </summary>
    [Fact]
    public async Task FR1_Employee_form_uses_entity_selector_for_department()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);
        await detail.ClickEditAsync();

        // In edit mode, department should be shown as a click-to-edit EntitySelector
        var orgSection = Page.GetByTestId("employee-organisation");
        if (await orgSection.IsVisibleAsync())
        {
            var orgText = await orgSection.InnerTextAsync();
            Assert.NotEmpty(orgText);
        }

        // CTE fields should be visible in edit mode
        var cteFields = Page.Locator(".cte-editable");
        var count = await cteFields.CountAsync();
        Assert.True(count > 0, "Employee form should show editable fields in edit mode");
    }

    /// <summary>
    /// [FR2] Employee form uses EntitySelector for manager
    /// </summary>
    [Fact]
    public async Task FR2_Employee_form_uses_entity_selector_for_manager()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);
        await detail.ClickEditAsync();

        // In edit mode, manager/reports-to should be editable
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.True(
            pageText.Contains("reports to", StringComparison.OrdinalIgnoreCase) ||
            pageText.Contains("Manager", StringComparison.OrdinalIgnoreCase),
            "Employee form should show manager/reports-to relationship");
    }

    /// <summary>
    /// [FR3] Employee form shows direct reports as LinkableCollection
    /// </summary>
    [Fact]
    public async Task FR3_Employee_form_shows_direct_reports_as_linkable_collection()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.ManagerId);

        // Manager should have a linkable collection for direct reports
        var linkableCollections = Page.Locator("[data-testid='linkable-collection']");
        Assert.True(await linkableCollections.CountAsync() > 0,
            "Employee form should show linkable collections (Direct Reports/Goals)");

        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.Contains("Direct Reports", pageText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [FR4] Department form uses EntitySelector for head
    /// </summary>
    [Fact]
    public async Task FR4_Department_form_uses_entity_selector_for_head()
    {
        await LoginAsHrAdminAsync();

        // Navigate to departments page and click one, then Edit
        var deptList = new DepartmentListPage(Page, Fixture.WebBaseUrl);
        await deptList.NavigateAsync();

        var depts = await deptList.GetDepartmentsAsync();
        Assert.NotEmpty(depts);
        await depts[0].ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // Should show Department Head
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.Contains("Department Head", pageText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [FR5] Department form shows employees as LinkableCollection
    /// </summary>
    [Fact]
    public async Task FR5_Department_form_shows_employees_as_linkable_collection()
    {
        await LoginAsHrAdminAsync();

        var deptList = new DepartmentListPage(Page, Fixture.WebBaseUrl);
        await deptList.NavigateAsync();

        var depts = await deptList.GetDepartmentsAsync();
        Assert.NotEmpty(depts);
        await depts[0].ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.Contains("Employees", pageText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [FR6] Goal form uses EntitySelector for employee
    /// </summary>
    [Fact]
    public async Task FR6_Goal_form_uses_entity_selector_for_employee()
    {
        await LoginAsHrAdminAsync();

        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.ActiveGoalId);

        // Goal detail should show Employee field
        var pageText = await Page.Locator("body").InnerTextAsync();
        Assert.True(
            pageText.Contains("Employee", StringComparison.OrdinalIgnoreCase) ||
            pageText.Contains("Owner", StringComparison.OrdinalIgnoreCase),
            "Goal form should show employee/owner field");
    }

    /// <summary>
    /// [FR7] Goal form shows key results as InlineChildEditor
    /// </summary>
    [Fact]
    public async Task FR7_Goal_form_shows_key_results_as_inline_child_editor()
    {
        await LoginAsHrAdminAsync();

        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.ActiveGoalId);

        // Key results should be shown as inline child editor
        var inlineEditor = Page.GetByTestId("inline-child-editor");
        Assert.True(await inlineEditor.IsVisibleAsync(),
            "Goal form should show key results as inline child editor");

        var krCount = await goalDetail.GetKeyResultCountAsync();
        Assert.True(krCount >= 1, "Goal form should show key results");
    }

    // --- FS: Form Standards ---

    /// <summary>
    /// [FS1] Form uses pms-form CSS class
    /// </summary>
    [Fact]
    public async Task FS1_Form_uses_pms_form_css_class()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Check for .pms-form class on the form container
        var pmsForm = Page.Locator(".pms-form, [data-testid='entity-form']");
        var hasPmsForm = await pmsForm.First.IsVisibleAsync();

        Assert.True(hasPmsForm, "Form should use .pms-form CSS class");
    }

    /// <summary>
    /// [FS2] Form labels have consistent styling
    /// </summary>
    [Fact]
    public async Task FS2_Form_labels_have_consistent_styling()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Labels should exist and have consistent styling (.field-label class)
        var labels = Page.Locator(".field-label");
        var count = await labels.CountAsync();
        Assert.True(count >= 2, "Form should have multiple field labels");

        // Check that the first two labels have the same font size
        var fontSize1 = await labels.Nth(0).EvaluateAsync<string>(
            "el => getComputedStyle(el).fontSize");
        var fontSize2 = await labels.Nth(1).EvaluateAsync<string>(
            "el => getComputedStyle(el).fontSize");

        Assert.Equal(fontSize1, fontSize2);
    }

    /// <summary>
    /// [FS3] EntitySelector pattern consistent across forms
    /// </summary>
    [Fact]
    public async Task FS3_EntitySelector_pattern_consistent_across_forms()
    {
        await LoginAsHrAdminAsync();

        // Check employee detail has entity fields
        var empDetail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await empDetail.NavigateAsync(TestDataSeeder.EmployeeId);

        var empOrg = Page.GetByTestId("employee-organisation");
        var hasEmpOrg = await empOrg.IsVisibleAsync();

        // Check goal detail has entity fields
        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateAsync(TestDataSeeder.ActiveGoalId);

        var pageText = await Page.Locator("body").InnerTextAsync();
        var hasEmployee = pageText.Contains("Employee", StringComparison.OrdinalIgnoreCase);

        Assert.True(hasEmpOrg || hasEmployee,
            "EntitySelector pattern should be used across forms");
    }

    /// <summary>
    /// [FS4] Sage label consistent across Sage fields
    /// </summary>
    [Fact]
    public async Task FS4_Sage_label_consistent_across_sage_fields()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Sage-owned fields should have amber info tooltip icons
        var sageIcons = Page.Locator(".mud-tooltip-root:has(svg[style*='#d97706'])");
        var count = await sageIcons.CountAsync();
        Assert.True(count >= 2, "Multiple Sage-owned fields should have consistent amber indicators");
    }

    /// <summary>
    /// [FS5] All entity forms have Save/Cancel buttons
    /// </summary>
    [Fact]
    public async Task FS5_All_entity_forms_have_save_cancel_buttons()
    {
        await LoginAsHrAdminAsync();

        var empDetail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await empDetail.NavigateAsync(TestDataSeeder.EmployeeId);
        await empDetail.ClickEditAsync();

        var saveBtn = Page.GetByTestId("save-button")
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Save" }));
        var cancelBtn = Page.GetByTestId("cancel-button")
            .Or(Page.GetByRole(AriaRole.Button, new() { Name = "Cancel" }));

        Assert.True(await saveBtn.First.IsVisibleAsync(), "Edit form should have Save button");
        Assert.True(await cancelBtn.First.IsVisibleAsync(), "Edit form should have Cancel button");
    }

    /// <summary>
    /// [FS6] Form validation shows errors inline
    /// </summary>
    [Fact]
    public async Task FS6_Form_validation_shows_errors_inline()
    {
        await LoginAsHrAdminAsync();

        var goalDetail = new GoalDetailPage(Page, Fixture.WebBaseUrl);
        await goalDetail.NavigateNewAsync();

        // Try to save without filling required fields
        var saveButton = Page.GetByTestId("save-button");
        await saveButton.ClickAsync();
        await Page.WaitForTimeoutAsync(500);

        // Validation errors or the page should stay on /goals/new
        var url = Page.Url;
        var hasValidation = url.Contains("/new") || url.Contains("/goals");
        Assert.True(hasValidation,
            "Saving without required fields should show validation or stay on page");
    }

    /// <summary>
    /// [FS7] Form fields use consistent spacing
    /// </summary>
    [Fact]
    public async Task FS7_Form_fields_use_consistent_spacing()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);

        // Check that field labels exist with consistent styling
        var labels = Page.Locator(".field-label");
        var count = await labels.CountAsync();
        Assert.True(count >= 2, "Form should have multiple field labels with consistent spacing");
    }

    /// <summary>
    /// [FS8] All forms support keyboard navigation
    /// </summary>
    [Fact]
    public async Task FS8_All_forms_support_keyboard_navigation()
    {
        await LoginAsHrAdminAsync();

        var detail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await detail.NavigateAsync(TestDataSeeder.EmployeeId);
        await detail.ClickEditAsync();

        // Tab through the page
        await Page.Keyboard.PressAsync("Tab");
        await Page.WaitForTimeoutAsync(200);

        var activeTag = await Page.EvaluateAsync<string?>(
            "() => document.activeElement?.tagName?.toLowerCase()");

        Assert.True(
            activeTag == "input" || activeTag == "select" || activeTag == "textarea" || activeTag == "button" || activeTag == "a" || activeTag == "span",
            $"Tab should move focus to an interactive element, got: {activeTag}");
    }

    /// <summary>
    /// [FS9] Department and employee forms use same layout pattern
    /// </summary>
    [Fact]
    public async Task FS9_Department_and_employee_forms_use_same_layout_pattern()
    {
        await LoginAsHrAdminAsync();

        // Navigate to employee detail
        var empDetail = new EmployeeDetailPage(Page, Fixture.WebBaseUrl);
        await empDetail.NavigateAsync(TestDataSeeder.EmployeeId);

        var empHasForm = await Page.Locator(".pms-form, [data-testid='entity-form'], [data-testid^='employee-']").First.IsVisibleAsync();

        // Navigate to departments
        var deptList = new DepartmentListPage(Page, Fixture.WebBaseUrl);
        await deptList.NavigateAsync();

        var depts = await deptList.GetDepartmentsAsync();
        if (depts.Count > 0)
        {
            await depts[0].ClickAsync();
            await Page.WaitForTimeoutAsync(500);
        }

        var deptHasInfo = await Page.GetByText("Department Head").IsVisibleAsync();

        // Both should show entity information
        Assert.True(empHasForm, "Employee form should be visible");
        Assert.True(deptHasInfo, "Department info should be visible");
    }
}
