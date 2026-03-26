using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects;

public class OrganogramPage : BasePage
{
    public OrganogramPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task NavigateAsync()
    {
        await NavigateAsync("/organogram");
        // Wait for nodes to render (JS chart) AND the dotNetRef to be set
        await Page.WaitForTimeoutAsync(2000);
        // Wait up to 5 more seconds for the chart JS interop to be initialized
        for (int i = 0; i < 10; i++)
        {
            var ready = await Page.EvaluateAsync<bool>(
                "() => !!window.pmsOrganogram?._dotNetRef");
            if (ready) break;
            await Page.WaitForTimeoutAsync(500);
        }
    }

    public async Task SearchAsync(string term)
    {
        // The search is a MudAutocomplete; data-testid is on the input directly
        var searchInput = Page.Locator("[data-testid='organogram-search']");
        // MudAutocomplete: the testid may be on the input or on a container
        var tagName = await searchInput.EvaluateAsync<string>("el => el.tagName");
        var target = tagName == "INPUT" ? searchInput : searchInput.Locator("input").First;
        await target.FillAsync(term);
        // Allow debounce and autocomplete to open
        await Page.WaitForTimeoutAsync(800);
    }

    public async Task ClickNodeAsync(string name)
    {
        // d3-org-chart renders nodes inside SVG foreignObject elements.
        // We need to find the node's data ID and invoke the dotNetRef callback directly,
        // since d3's click handler may not fire from Playwright DOM clicks.
        var clicked = await Page.EvaluateAsync<bool>(@"(name) => {
            const spans = document.querySelectorAll('[data-testid=""org-node-name""]');
            for (const span of spans) {
                if (span.textContent.trim() === name) {
                    const foreignObj = span.closest('foreignObject');
                    if (foreignObj) {
                        const gElem = foreignObj.parentElement;
                        if (gElem && gElem.__data__ && gElem.__data__.data) {
                            const nodeData = gElem.__data__.data;
                            // Call the .NET interop directly
                            if (window.pmsOrganogram && window.pmsOrganogram._dotNetRef) {
                                window.pmsOrganogram._dotNetRef.invokeMethodAsync(
                                    'OnNodeClickedJs', String(nodeData.id), nodeData.nodeType || 'department'
                                );
                                // Also update selection state
                                window.pmsOrganogram._selectedNodeId = String(nodeData.id);
                                return true;
                            }
                            // Fallback: try dispatching click on the g element
                            gElem.dispatchEvent(new MouseEvent('click', { bubbles: true }));
                            return true;
                        }
                    }
                    // Fallback: click the span itself
                    span.click();
                    return true;
                }
            }
            return false;
        }", name);

        if (!clicked)
        {
            // Final fallback: click by text
            await Page.GetByText(name, new() { Exact = false }).First.ClickAsync();
        }
    }

    public async Task<bool> IsPanelVisibleAsync()
    {
        var panel = TestId("organogram-panel");
        try
        {
            return await panel.IsVisibleAsync();
        }
        catch
        {
            return false;
        }
    }

    public async Task<string?> GetPanelNameAsync()
    {
        var panelName = TestId("panel-employee-name");
        if (await panelName.IsVisibleAsync())
            return await panelName.InnerTextAsync();
        return null;
    }

    public async Task<IReadOnlyList<string>> GetVisibleNodeNamesAsync()
    {
        var nodes = TestId("org-node-name");
        var count = await nodes.CountAsync();
        var names = new List<string>();
        for (var i = 0; i < count; i++)
            names.Add(await nodes.Nth(i).InnerTextAsync());
        return names;
    }
}
