using Microsoft.Playwright;

namespace PMS.Playwright.Tests.PageObjects.Shared;

/// <summary>
/// Helper for interacting with MudBlazor DataGrid / Table components.
/// Provides common grid operations: row access, search, sort, filter, export.
/// </summary>
public class MudGridHelper
{
    private readonly IPage _page;

    public MudGridHelper(IPage page)
    {
        _page = page;
    }

    /// <summary>
    /// Get all visible data rows in the grid (excludes header/footer).
    /// </summary>
    public async Task<IReadOnlyList<ILocator>> GetRowsAsync()
    {
        var rows = _page.Locator(".mud-table-body .mud-table-row");
        var count = await rows.CountAsync();
        var list = new List<ILocator>();
        for (var i = 0; i < count; i++)
            list.Add(rows.Nth(i));
        return list;
    }

    /// <summary>
    /// Get the total number of data rows.
    /// </summary>
    public async Task<int> GetRowCountAsync()
    {
        var rows = _page.Locator(".mud-table-body .mud-table-row");
        return await rows.CountAsync();
    }

    /// <summary>
    /// Get text content of a specific cell by row and column index (0-based).
    /// </summary>
    public async Task<string> GetCellAsync(int row, int column)
    {
        var cell = _page.Locator($".mud-table-body .mud-table-row:nth-child({row + 1}) .mud-table-cell:nth-child({column + 1})");
        return await cell.InnerTextAsync();
    }

    /// <summary>
    /// Type a search term into the grid's search input.
    /// The grid search box has data-testid="grid-search" and a placeholder starting with "Search".
    /// MudTextField renders the actual input as a child input element.
    /// </summary>
    public async Task SearchAsync(string term)
    {
        // data-testid="grid-search" may be on the input directly or on a container
        var searchInput = _page.Locator("[data-testid='grid-search']")
            .Or(_page.GetByPlaceholder("Search"))
            .Or(_page.Locator("[data-testid='grid-search'] input"));

        var target = searchInput.First;
        // If the matched element is not an input, look for the nested input
        var tagName = await target.EvaluateAsync<string>("el => el.tagName");
        if (tagName != "INPUT")
            target = target.Locator("input").First;

        await target.FillAsync(term);
        // Allow debounce
        await _page.WaitForTimeoutAsync(500);
    }

    /// <summary>
    /// Click a column's sort label to sort by that column.
    /// MudTable uses MudTableSortLabel which renders as a clickable span inside th.
    /// </summary>
    public async Task ClickSortAsync(string columnName)
    {
        // Find the sort label span by its text content within the table header
        var sortLabel = _page.Locator(".mud-table-sort-label").Filter(new() { HasText = columnName });
        if (await sortLabel.CountAsync() > 0)
        {
            await sortLabel.First.ClickAsync();
        }
        else
        {
            // Fallback: click the column header itself
            var header = _page.GetByRole(AriaRole.Columnheader, new() { Name = columnName });
            await header.ClickAsync();
        }
        await _page.WaitForTimeoutAsync(300);
    }

    /// <summary>
    /// Set a filter on a column using the Excel-style dropdown filter pattern.
    /// The grids use MudIconButton (filter icon) next to the column sort label,
    /// which opens a popup with MudCheckBox items for each filter value.
    /// </summary>
    public async Task SetFilterAsync(string columnName, string value)
    {
        // Find the column header containing the column name, then click its filter icon button
        // The filter icon is a sibling MudIconButton inside the same flex container as the sort label
        var headerCell = _page.Locator("th").Filter(new() { HasText = columnName });
        var filterButton = headerCell.Locator("button").Filter(new() { Has = _page.Locator(".mud-icon-root") });

        if (await filterButton.CountAsync() > 0)
        {
            await filterButton.First.ClickAsync();
            await _page.WaitForTimeoutAsync(300);

            // In the popup, find and click the checkbox for the desired value
            var checkbox = _page.Locator(".mud-paper").Last
                .Locator(".mud-checkbox").Filter(new() { HasText = value });

            if (await checkbox.CountAsync() > 0)
            {
                await checkbox.First.ClickAsync();
                await _page.WaitForTimeoutAsync(300);

                // Close the filter popup by clicking away
                await _page.Locator("body").ClickAsync(new() { Position = new() { X = 0, Y = 0 } });
                await _page.WaitForTimeoutAsync(300);
            }
        }
        else
        {
            // Fallback: try a direct filter input if present
            var filterInput = _page.Locator($"[data-testid='filter-{columnName.ToLowerInvariant()}']")
                .Or(_page.GetByPlaceholder($"Filter {columnName}"));
            if (await filterInput.First.IsVisibleAsync())
            {
                await filterInput.First.FillAsync(value);
                await _page.WaitForTimeoutAsync(500);
            }
        }
    }

    /// <summary>
    /// Click the CSV export button.
    /// The export button has data-testid="grid-export" and tooltip "Export to CSV".
    /// </summary>
    public async Task ExportAsync()
    {
        var exportButton = _page.Locator("[data-testid='grid-export']")
            .Or(_page.GetByRole(AriaRole.Button, new() { Name = "Export" }))
            .Or(_page.GetByRole(AriaRole.Button, new() { Name = "Export to CSV" }));
        await exportButton.First.ClickAsync();
    }

    /// <summary>
    /// Get the pagination info text (e.g. "1-10 of 25").
    /// </summary>
    public async Task<string?> GetPaginationInfoAsync()
    {
        var pagination = _page.Locator(".mud-table-pagination-information");
        if (await pagination.IsVisibleAsync())
            return await pagination.InnerTextAsync();
        return null;
    }

    /// <summary>
    /// Go to the next page in the grid.
    /// </summary>
    public async Task NextPageAsync()
    {
        var nextButton = _page.Locator(".mud-table-pagination-actions button:last-child");
        await nextButton.ClickAsync();
        await _page.WaitForTimeoutAsync(300);
    }
}
