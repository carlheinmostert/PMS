using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

// Force invariant culture so decimal separator is always "." in the report
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args.Length < 4)
{
    Console.Error.WriteLine("Usage: ReportGenerator <results-base-dir> <output-file> <commit> <date>");
    Console.Error.WriteLine("  results-base-dir: parent of tier1/ and tier2/ subdirectories");
    return 1;
}

var resultsBaseDir = args[0];
var outputFile = args[1];
var commit = args[2];
var date = args[3];

var tier1Dir = Path.Combine(resultsBaseDir, "tier1");
var tier2Dir = Path.Combine(resultsBaseDir, "tier2");
var tier2Ran = Directory.Exists(tier2Dir) && Directory.GetFiles(tier2Dir, "*.trx").Length > 0;

// Parse all TRX files from each tier directory
var tier1Results = ParseAllTrx(tier1Dir);
var tier2Results = tier2Ran ? ParseAllTrx(tier2Dir) : [];

// Generate report
var sb = new StringBuilder();

sb.AppendLine($"# Test Report -- {date} (commit {commit})");
sb.AppendLine();

// Table of Contents
sb.AppendLine("## Table of Contents");
sb.AppendLine();
sb.AppendLine("- [Summary](#summary)");
sb.AppendLine("- [Criteria Coverage](#criteria-coverage)");
sb.AppendLine("- [All Tests](#all-tests)");
sb.AppendLine("- [Failures](#failures)");
sb.AppendLine("- [Manual Verification](#manual-verification)");
sb.AppendLine("- [Coverage Notes](#coverage-notes)");
sb.AppendLine("- [Version History](#version-history)");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Summary table
var tier1Passed = tier1Results.Count(r => r.Outcome == "Passed");
var tier1Failed = tier1Results.Count(r => r.Outcome == "Failed");
var tier1Total = tier1Results.Count;
var tier1Duration = tier1Results.Sum(r => r.Duration.TotalSeconds);

var tier2Passed = tier2Results.Count(r => r.Outcome == "Passed");
var tier2Failed = tier2Results.Count(r => r.Outcome == "Failed");
var tier2Total = tier2Results.Count;
var tier2Duration = tier2Results.Sum(r => r.Duration.TotalSeconds);

var totalPassed = tier1Passed + tier2Passed;
var totalFailed = tier1Failed + tier2Failed;
var totalTotal = tier1Total + tier2Total;

sb.AppendLine("## Summary");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine("| Tier | Passed | Failed | Total | Duration |");
sb.AppendLine("|------|--------|--------|-------|----------|");
sb.AppendLine($"| Tier 1: Unit/Integration | {tier1Passed} | {tier1Failed} | {tier1Total} | {FormatDuration(tier1Duration)} |");

if (tier2Ran)
    sb.AppendLine($"| Tier 2: E2E (Playwright) | {tier2Passed} | {tier2Failed} | {tier2Total} | {FormatDuration(tier2Duration)} |");
else
    sb.AppendLine("| Tier 2: E2E (Playwright) | -- | -- | -- | (skipped) |");

sb.AppendLine($"| **Total** | **{totalPassed}** | **{totalFailed}** | **{totalTotal}** | **{FormatDuration(tier1Duration + tier2Duration)}** |");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Criteria Coverage -- split into mapped and unmapped
var allResults = tier1Results.Concat(tier2Results).ToList();
var mapped = allResults
    .Select(r => new { Result = r, CriteriaId = ExtractCriteriaId(r.TestName) })
    .ToList();

var withCriteria = mapped
    .Where(x => x.CriteriaId != null)
    .OrderBy(x => x.CriteriaId, StringComparer.OrdinalIgnoreCase)
    .ThenBy(x => x.Result.TestName)
    .ToList();

var unmapped = mapped
    .Where(x => x.CriteriaId == null)
    .OrderBy(x => x.Result.TestName)
    .ToList();

if (withCriteria.Count > 0)
{
    sb.AppendLine("## Criteria Coverage");
    sb.AppendLine();
    sb.AppendLine("[^ toc](#table-of-contents)");
    sb.AppendLine();
    sb.AppendLine("| Criteria | Test | Result | Duration |");
    sb.AppendLine("|----------|------|--------|----------|");

    foreach (var item in withCriteria)
    {
        var shortName = ShortenTestName(item.Result.TestName);
        var icon = item.Result.Outcome == "Passed" ? "PASS" : "FAIL";
        sb.AppendLine($"| {item.CriteriaId} | {shortName} | {icon} | {FormatTestDuration(item.Result.Duration)} |");
    }
    sb.AppendLine();
    sb.AppendLine("---");
    sb.AppendLine();
}

// All tests table (grouped by project)
sb.AppendLine("## All Tests");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();

var byProject = allResults
    .GroupBy(r => ExtractProject(r.TestName))
    .OrderBy(g => g.Key);

foreach (var group in byProject)
{
    var projPassed = group.Count(r => r.Outcome == "Passed");
    var projTotal = group.Count();
    var projStatus = projPassed == projTotal ? "all passed" : $"{projTotal - projPassed} failed";
    sb.AppendLine($"### {group.Key} ({projPassed}/{projTotal} {projStatus})");
    sb.AppendLine();
    sb.AppendLine("[^ toc](#table-of-contents)");
    sb.AppendLine();
    sb.AppendLine("| Test | Result | Duration |");
    sb.AppendLine("|------|--------|----------|");

    foreach (var r in group.OrderBy(r => r.TestName))
    {
        var shortName = ShortenTestName(r.TestName);
        var icon = r.Outcome == "Passed" ? "PASS" : "FAIL";
        sb.AppendLine($"| {shortName} | {icon} | {FormatTestDuration(r.Duration)} |");
    }
    sb.AppendLine();
}

sb.AppendLine("---");
sb.AppendLine();

// Failures section
var failures = allResults.Where(r => r.Outcome == "Failed").ToList();
sb.AppendLine("## Failures");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();

if (failures.Count > 0)
{
    sb.AppendLine("| Test | Error |");
    sb.AppendLine("|------|-------|");
    foreach (var f in failures)
    {
        var shortName = ShortenTestName(f.TestName);
        var error = SanitizeForMarkdown(f.ErrorMessage ?? "(no error message)");
        if (error.Length > 200)
            error = error[..200] + "...";
        sb.AppendLine($"| {shortName} | {error} |");
    }
}
else
{
    sb.AppendLine("No failures.");
}
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Manual Verification
sb.AppendLine("## Manual Verification");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine("The following criteria require manual testing. Update the Status column after verification.");
sb.AppendLine();
sb.AppendLine("| Criteria | Description | Status | Tested By | Date | Notes |");
sb.AppendLine("|----------|-------------|--------|-----------|------|-------|");
sb.AppendLine("| WA-PIN | PIN setup flow on real WhatsApp device | Pending | | | |");
sb.AppendLine("| WA-MENU | Main menu reply buttons render correctly on phone | Pending | | | |");
sb.AppendLine("| WA-GOALS | Goal list message renders on phone | Pending | | | |");
sb.AppendLine("| WA-DETAIL | Goal detail with KRs renders on phone | Pending | | | |");
sb.AppendLine("| WA-UPDATE-SIMPLE | Simple progress update flow on phone | Pending | | | |");
sb.AppendLine("| WA-UPDATE-KR | KR update with boolean Yes/No on phone | Pending | | | |");
sb.AppendLine("| WA-NAV | Home/back navigation works on phone | Pending | | | |");
sb.AppendLine("| WA-STATUS | Status notifications don't cause errors | Pending | | | |");
sb.AppendLine("| EX1-EX16 | Excel export: tables, dropdowns, formatting, headers | Pending | | | |");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Coverage gap analysis
var mappedCriteria = withCriteria
    .Select(x => x.CriteriaId!)
    .Distinct()
    .ToHashSet();

sb.AppendLine("## Coverage Notes");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine($"- **Mapped criteria:** {mappedCriteria.Count} distinct criteria IDs found in test names");
sb.AppendLine($"- **Unmapped tests:** {unmapped.Count} tests without criteria prefix");
sb.AppendLine($"- **Test projects:** {byProject.Count()}");
sb.AppendLine($"- **Report generated:** {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
sb.AppendLine();
sb.AppendLine("---");
sb.AppendLine();

// Version History
sb.AppendLine("## Version History");
sb.AppendLine();
sb.AppendLine("[^ toc](#table-of-contents)");
sb.AppendLine();
sb.AppendLine("| Version | Date | Summary |");
sb.AppendLine("|---------|------|---------|");
sb.AppendLine($"| 1.0 | {date} | Initial automated test run (commit {commit}) |");
sb.AppendLine();

File.WriteAllText(outputFile, sb.ToString());
Console.WriteLine($"Report written: {outputFile}");
Console.WriteLine($"  Tier 1: {tier1Passed}/{tier1Total} passed");
if (tier2Ran)
    Console.WriteLine($"  Tier 2: {tier2Passed}/{tier2Total} passed");
Console.WriteLine($"  Criteria mapped: {mappedCriteria.Count}");

return 0;

// --- Helpers ---

static List<TestResult> ParseAllTrx(string directory)
{
    var results = new List<TestResult>();
    if (!Directory.Exists(directory)) return results;

    foreach (var file in Directory.GetFiles(directory, "*.trx"))
    {
        results.AddRange(ParseTrx(file));
    }
    return results;
}

static List<TestResult> ParseTrx(string path)
{
    var results = new List<TestResult>();
    var doc = XDocument.Load(path);
    var ns = doc.Root?.GetDefaultNamespace() ?? XNamespace.None;

    var unitTestResults = doc.Descendants(ns + "UnitTestResult");
    foreach (var el in unitTestResults)
    {
        var testName = el.Attribute("testName")?.Value ?? "";
        var outcome = el.Attribute("outcome")?.Value ?? "Unknown";
        var durationStr = el.Attribute("duration")?.Value;

        TimeSpan duration = TimeSpan.Zero;
        if (durationStr != null)
            TimeSpan.TryParse(durationStr, out duration);

        string? errorMessage = null;
        var errorInfo = el.Descendants(ns + "ErrorInfo").FirstOrDefault();
        if (errorInfo != null)
        {
            errorMessage = errorInfo.Element(ns + "Message")?.Value;
        }

        results.Add(new TestResult(testName, outcome, duration, errorMessage));
    }

    return results;
}

static string? ExtractCriteriaId(string testName)
{
    // Test names from TRX: PMS.xxx.Tests.TestClass.MethodName
    var methodName = testName.Split('.').Last();

    // Pattern: PREFIX_rest where prefix is 1-4 uppercase letters + 1-3 digits
    // Matches: AA2_, G1_, GL10_, CE12_, D1_, FR1_, FC1_, etc.
    var match = Regex.Match(methodName, @"^([A-Z]{1,4}\d{1,3})_");
    if (match.Success) return match.Groups[1].Value;

    // WA prefix patterns: WA_PIN_setup -> WA-PIN
    var waMatch = Regex.Match(methodName, @"^(WA)_([A-Z][A-Z0-9]*)_");
    if (waMatch.Success) return $"WA-{waMatch.Groups[2].Value}";

    // BUG prefix: BUG3_something -> BUG-3
    var bugMatch = Regex.Match(methodName, @"^BUG(\d+)_");
    if (bugMatch.Success) return $"BUG-{bugMatch.Groups[1].Value}";

    return null; // unmapped
}

static string ExtractProject(string testName)
{
    // PMS.Domain.Tests.Entities.GoalTests.Method -> PMS.Domain.Tests
    var parts = testName.Split('.');
    // Find the segment ending in "Tests"
    for (int i = 0; i < parts.Length; i++)
    {
        if (parts[i] == "Tests" && i >= 1)
            return string.Join(".", parts[..( i + 1)]);
    }
    // Fallback: first 3 segments
    return parts.Length >= 3 ? string.Join(".", parts[..3]) : testName;
}

static string ShortenTestName(string fullName)
{
    // PMS.Domain.Tests.Entities.GoalTests.New_goal_defaults_to_Draft_status
    // -> GoalTests.New_goal_defaults_to_Draft_status
    var parts = fullName.Split('.');
    if (parts.Length >= 2)
        return string.Join(".", parts[^2..]);
    return fullName;
}

static string FormatDuration(double seconds)
{
    if (seconds < 1) return $"{seconds * 1000:F0}ms";
    if (seconds < 60) return $"{seconds:F1}s";
    return $"{seconds / 60:F1}m";
}

static string FormatTestDuration(TimeSpan duration)
{
    if (duration.TotalSeconds < 1) return $"{duration.TotalMilliseconds:F0}ms";
    return $"{duration.TotalSeconds:F1}s";
}

static string SanitizeForMarkdown(string text)
{
    return text
        .Replace("\r\n", " ")
        .Replace("\n", " ")
        .Replace("|", "\\|")
        .Trim();
}

record TestResult(string TestName, string Outcome, TimeSpan Duration, string? ErrorMessage);
