using System.Net.Http.Json;
using Microsoft.Playwright;

namespace PMS.Playwright.Tests.Fixtures;

/// <summary>
/// Shared fixture for Playwright E2E tests.
/// Uses the real running API and WASM app — no WebApplicationFactory.
/// Start both servers before running tests:
///   dotnet watch --project src/PMS.Api
///   dotnet watch --project src/PMS.Web
/// </summary>
public class PmsFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;

    /// <summary>
    /// Base URL of the real API server.
    /// Defaults to http://localhost:5191; override with PMS_API_BASE_URL env var.
    /// </summary>
    public string ApiBaseUrl { get; } =
        Environment.GetEnvironmentVariable("PMS_API_BASE_URL") ?? "http://localhost:5191";

    /// <summary>
    /// Base URL of the Blazor WASM frontend.
    /// Defaults to http://localhost:5038; override with PMS_WEB_BASE_URL env var.
    /// </summary>
    public string WebBaseUrl { get; } =
        Environment.GetEnvironmentVariable("PMS_WEB_BASE_URL") ?? "http://localhost:5038";

    /// <summary>
    /// Discovered test users from the real database, populated during InitializeAsync.
    /// </summary>
    public TestUsers Users { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // Verify API is reachable and authenticate as HRAdmin for user discovery
        using var http = new HttpClient { BaseAddress = new Uri(ApiBaseUrl) };
        try
        {
            var loginResponse = await http.PostAsJsonAsync("/api/v1/auth/login",
                new { email = "sarah.mokoena@company.co.za" });
            loginResponse.EnsureSuccessStatusCode();
            var loginResult = await loginResponse.Content.ReadFromJsonAsync<LoginResult>();
            if (loginResult?.Token is not null)
                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", loginResult.Token);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Cannot reach API at {ApiBaseUrl}. Start the API first: dotnet run --project src/PMS.Api", ex);
        }

        // Verify WASM app is reachable
        using var webHttp = new HttpClient();
        try
        {
            var response = await webHttp.GetAsync(WebBaseUrl);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Cannot reach web app at {WebBaseUrl}. Start it first: dotnet watch --project src/PMS.Web", ex);
        }

        // Discover test users and entity IDs from real database
        Users = await TestUsers.DiscoverAsync(http);

        // Populate TestDataSeeder static fields for backward compatibility
        TestDataSeeder.HrAdminEmail = Users.HrAdminEmail;
        TestDataSeeder.ManagerEmail = Users.ManagerEmail;
        TestDataSeeder.EmployeeEmail = Users.EmployeeEmail;
        TestDataSeeder.HrAdminId = Users.HrAdminId;
        TestDataSeeder.ManagerId = Users.ManagerId;
        TestDataSeeder.EmployeeId = Users.EmployeeId;
        TestDataSeeder.EngineeringDeptId = Users.DepartmentId;
        TestDataSeeder.HrDeptId = Users.HrDepartmentId;
        TestDataSeeder.DraftGoalId = Users.DraftGoalId;
        TestDataSeeder.ActiveGoalId = Users.ActiveGoalId;
        TestDataSeeder.HrAdminName = Users.HrAdminName;
        TestDataSeeder.ManagerName = Users.ManagerName;
        TestDataSeeder.EmployeeName = Users.EmployeeName;
        TestDataSeeder.ActiveGoalTitle = Users.ActiveGoalTitle;
        TestDataSeeder.DepartmentName = Users.DepartmentName;
        TestDataSeeder.IsInitialized = true;

        // Install Playwright browsers (no-op if already installed)
        var exitCode = Microsoft.Playwright.Program.Main(["install", "chromium"]);
        if (exitCode != 0)
            throw new InvalidOperationException($"Playwright browser install failed with exit code {exitCode}");

        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
    }

    /// <summary>
    /// Creates a new Chromium browser instance for a test.
    /// </summary>
    public async Task<IBrowser> CreateBrowserAsync()
    {
        if (_playwright is null)
            throw new InvalidOperationException("Fixture not initialized. Call InitializeAsync first.");

        return await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = Environment.GetEnvironmentVariable("PMS_HEADED") != "1"
        });
    }

    public Task DisposeAsync()
    {
        _playwright?.Dispose();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Test users and entity IDs discovered from the real database at fixture startup.
/// </summary>
public class TestUsers
{
    public required string HrAdminEmail { get; init; }
    public required string HrAdminName { get; init; }
    public required Guid HrAdminId { get; init; }
    public required string ManagerEmail { get; init; }
    public required string ManagerName { get; init; }
    public required Guid ManagerId { get; init; }
    public required string EmployeeEmail { get; init; }
    public required string EmployeeName { get; init; }
    public required Guid EmployeeId { get; init; }
    public required Guid DepartmentId { get; init; }
    public required Guid HrDepartmentId { get; init; }
    public required Guid DraftGoalId { get; init; }
    public required Guid ActiveGoalId { get; init; }
    public required string ActiveGoalTitle { get; init; }
    public required string DepartmentName { get; init; }

    public static async Task<TestUsers> DiscoverAsync(HttpClient http)
    {
        var employees = await http.GetFromJsonAsync<List<EmployeeDto>>("/api/v1/employees")
            ?? throw new InvalidOperationException("No employees found in database");

        var hrAdmin = employees.FirstOrDefault(e => e.Role.Contains("HRAdmin"))
            ?? throw new InvalidOperationException("No HRAdmin user found in database");

        var manager = employees.FirstOrDefault(e =>
            e.Role.Contains("Manager") && !e.Role.Contains("HRAdmin"))
            ?? throw new InvalidOperationException("No Manager-only user found in database");

        var employee = employees.FirstOrDefault(e => e.Role == "Employee")
            ?? throw new InvalidOperationException("No Employee-only user found in database");

        // Discover goals
        var goals = await http.GetFromJsonAsync<List<GoalDto>>("/api/v1/goals") ?? [];
        var draftGoal = goals.FirstOrDefault(g => g.Status == "Draft");
        var activeGoal = goals.FirstOrDefault(g => g.Status == "Active");

        // Discover departments
        var departments = await http.GetFromJsonAsync<List<DepartmentDto>>("/api/v1/departments") ?? [];
        var anyDept = departments.FirstOrDefault();
        var hrDept = departments.FirstOrDefault(d =>
            d.Name.Contains("HR", StringComparison.OrdinalIgnoreCase) ||
            d.Name.Contains("Human", StringComparison.OrdinalIgnoreCase))
            ?? anyDept;

        return new TestUsers
        {
            HrAdminEmail = hrAdmin.Email,
            HrAdminName = hrAdmin.FullName,
            HrAdminId = hrAdmin.Id,
            ManagerEmail = manager.Email,
            ManagerName = manager.FullName,
            ManagerId = manager.Id,
            EmployeeEmail = employee.Email,
            EmployeeName = employee.FullName,
            EmployeeId = employee.Id,
            DepartmentId = anyDept?.Id ?? Guid.Empty,
            HrDepartmentId = hrDept?.Id ?? Guid.Empty,
            DraftGoalId = draftGoal?.Id ?? Guid.Empty,
            ActiveGoalId = activeGoal?.Id ?? Guid.Empty,
            ActiveGoalTitle = activeGoal?.Title ?? "",
            DepartmentName = anyDept?.Name ?? "",
        };
    }

    private record EmployeeDto(Guid Id, string Email, string FullName, string Role);
    private record GoalDto(Guid Id, string Title, string Status);
    private record DepartmentDto(Guid Id, string Name);
}

internal record LoginResult(string? Token);
