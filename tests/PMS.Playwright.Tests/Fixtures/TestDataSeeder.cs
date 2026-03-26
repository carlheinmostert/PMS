namespace PMS.Playwright.Tests.Fixtures;

/// <summary>
/// Provides discovered IDs and emails from the real database.
/// Populated by TestUsers during fixture initialization.
/// Tests reference these for navigation (e.g., /employees/{id}).
/// </summary>
public static class TestDataSeeder
{
    // These are populated at runtime by PmsFixture.InitializeAsync
    // via DiscoverIdsAsync. Tests that need specific entity IDs
    // should use the API to look them up.

    // Emails (populated from TestUsers after discovery)
    public static string HrAdminEmail { get; internal set; } = "";
    public static string ManagerEmail { get; internal set; } = "";
    public static string EmployeeEmail { get; internal set; } = "";

    // Employee IDs (discovered from real database)
    public static Guid HrAdminId { get; internal set; }
    public static Guid ManagerId { get; internal set; }
    public static Guid EmployeeId { get; internal set; }

    // Department IDs (discovered from real database)
    public static Guid EngineeringDeptId { get; internal set; }
    public static Guid HrDeptId { get; internal set; }

    // Goal IDs (discovered from real database -- first available goals)
    public static Guid DraftGoalId { get; internal set; }
    public static Guid ActiveGoalId { get; internal set; }

    // Discovered names for data-driven tests
    public static string HrAdminName { get; internal set; } = "";
    public static string ManagerName { get; internal set; } = "";
    public static string EmployeeName { get; internal set; } = "";
    public static string ActiveGoalTitle { get; internal set; } = "";
    public static string DepartmentName { get; internal set; } = "";

    public static bool IsInitialized { get; internal set; }
}
