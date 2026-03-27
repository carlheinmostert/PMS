#!/bin/bash
set -euo pipefail

# Navigate to solution root
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
SOLUTION_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
cd "$SOLUTION_DIR"

COMMIT=$(git rev-parse --short HEAD)
DATE=$(date +%Y-%m-%d)
TIME=$(date +%H%M%S)
REPORT_DIR="docs/test-reports"
REPORT_FILE="$REPORT_DIR/test-report-$DATE-$TIME.md"
RESULTS_DIR="TestResults"
TIER1_DIR="$RESULTS_DIR/tier1"
TIER2_DIR="$RESULTS_DIR/tier2"
FULL_RUN=false

if [ "${1:-}" = "--full" ]; then
    FULL_RUN=true
fi

mkdir -p "$REPORT_DIR"

# Clean previous results
rm -rf "$TIER1_DIR" "$TIER2_DIR"
mkdir -p "$TIER1_DIR" "$TIER2_DIR"

echo "=== PMS Test Report Generator ==="
echo "Commit: $COMMIT"
echo "Date:   $DATE"
echo ""

# Build the report generator first (separate from solution)
echo "Building report generator..."
dotnet build scripts/ReportGenerator/ReportGenerator.csproj 2>&1 | tail -5

echo ""
echo "Running Tier 1 tests (Unit + Integration)..."
# Use default trx filenames (auto-generated unique per project).
# || true so we get the report even when tests fail.
dotnet test PMS.slnx \
    --filter "FullyQualifiedName!~Playwright" \
    --logger "trx" \
    --results-directory "$TIER1_DIR" \
    2>&1 | tail -30 || true

TIER2_RAN=false
if [ "$FULL_RUN" = true ]; then
    echo ""
    echo "Running Tier 2 tests (Playwright E2E)..."
    dotnet test tests/PMS.Playwright.Tests/PMS.Playwright.Tests.csproj \
        --logger "trx" \
        --results-directory "$TIER2_DIR" \
        2>&1 | tail -30 || true
    TIER2_RAN=true
fi

# Verify we got results
TIER1_COUNT=$(find "$TIER1_DIR" -name "*.trx" 2>/dev/null | wc -l | tr -d ' ')
if [ "$TIER1_COUNT" -eq 0 ]; then
    echo "ERROR: No .trx files found in $TIER1_DIR. Build or test execution failed."
    exit 1
fi
echo ""
echo "Found $TIER1_COUNT Tier 1 result file(s)."

echo "Generating report..."
dotnet run --project scripts/ReportGenerator --no-build -- "$TIER1_DIR" "$TIER2_DIR" "$REPORT_FILE" "$COMMIT" "$DATE" "$TIER2_RAN"

echo ""
echo "Report generated: $REPORT_FILE"
