# S6 -- Testing Strategy Specification

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Test Tiers](#test-tiers)
  - [Tier 1: Fast Gate (every commit)](#tier-1-fast-gate-every-commit)
  - [Tier 2: Full E2E (nightly/on-demand)](#tier-2-full-e2e-nightlyon-demand)
  - [Tier 3: Manual Verification](#tier-3-manual-verification)
- [Acceptance Criteria Documents (T-series)](#acceptance-criteria-documents-t-series)
- [Test Reports (single source of truth)](#test-reports-single-source-of-truth)
- [Test Naming Convention](#test-naming-convention)
- [Test Infrastructure](#test-infrastructure)
  - [Fixtures](#fixtures)
  - [Mocking](#mocking)
  - [Page Objects (Playwright)](#page-objects-playwright)
- [Running Tests](#running-tests)
- [CI/CD Integration (future)](#cicd-integration-future)
- [Principles](#principles)

---

## Version History

[^ toc](#table-of-contents)

| Version | Date       | Summary                                      |
|---------|------------|----------------------------------------------|
| 1.0     | 2026-03-26 | Initial testing strategy specification        |
| 1.1     | 2026-03-26 | Updated to reflect test reports as single source of truth for all results (automated + manual). T-documents simplified to pure specifications. |
| 1.2     | 2026-03-27 | T1 is the single growing acceptance criteria document for all phases (not one T-document per phase). |

---

## Overview

[^ toc](#table-of-contents)

The PMS testing strategy uses a tiered approach: fast unit/integration tests gate every commit, full E2E browser tests run nightly/on-demand, and manual verification covers channels that cannot be automated (WhatsApp real device, Excel visual formatting). Each test maps to acceptance criteria in T1, the single living acceptance criteria document that grows across all phases. An auto-generated test report bridges automated results with acceptance criteria.

---

## Test Tiers

[^ toc](#table-of-contents)

### Tier 1: Fast Gate (every commit)

[^ toc](#table-of-contents)

- **Unit tests** (Domain, Application): entity logic, flow routing, command handlers, FK resolution
- **Integration tests** (Infrastructure, API, WhatsApp): repository, jobs, controller endpoints, webhook pipeline
- **Component tests** (Web/bUnit): Blazor component rendering, properties, events
- **Framework**: xUnit, NSubstitute, EF Core InMemory, WebApplicationFactory
- **No external dependencies**: no running servers, no database, no browser
- **Blocks merge if any fail**
- **Target**: under 30 seconds

Current inventory:

| Project | Tests | Coverage |
|---------|-------|----------|
| PMS.Domain.Tests | 24 | Entity logic, calculations, boolean KR |
| PMS.Application.Tests | 49 | Command handlers, WhatsApp flows, import engine FK resolution |
| PMS.Infrastructure.Tests | 14 | Repository, Excel provider, Hangfire jobs |
| PMS.Api.Tests | 8 | Controller endpoints, role-based access, auth |
| PMS.Web.Tests | 38 | bUnit component tests |
| PMS.WhatsApp.Tests | 15 | Webhook integration with mock HTTP |
| **Total** | **148** | |

### Tier 2: Full E2E (nightly/on-demand)

[^ toc](#table-of-contents)

- **Playwright browser tests**: real Chromium driving the Blazor WASM frontend
- **Requires**: API running on :5191, Web on :5038, PostgreSQL with seed data
- **Framework**: Playwright for .NET, page objects, shared fixture with user discovery
- **Login**: JWT injected into localStorage (bypasses login page UI for reliability)
- **Covers**: login, navigation, CRUD workflows, organogram, data sync, click-to-edit, form components, grid features, accessibility
- **Target**: under 15 minutes

Current: 143 tests (133 passing, 10 UI assertion failures to fix)

### Tier 3: Manual Verification

[^ toc](#table-of-contents)

- **WhatsApp real device**: PIN setup, button/list message rendering, goal flows on actual phone
- **Excel export visual**: table formatting, dropdowns, frozen headers, conditional formatting
- **Visual regression**: layout, spacing, responsive design
- **Cannot be automated** without significant infrastructure investment
- **Tracked in test reports** via the Manual Verification table (user updates after testing)

---

## Acceptance Criteria Documents (T-series)

[^ toc](#table-of-contents)

**T1** is the single acceptance criteria document for the entire product. It is not phase-specific -- it grows as each phase delivers new features:

- **One document**: all criteria live in T1, not separate T2/T3 files
- **Grouped by feature area**: sections are organized by domain (Goals, Reviews, Feedback, etc.), not by phase
- **Phase tagging**: each criteria row can optionally note which phase introduced it
- **Living document**: Phase 2 criteria are added to T1 as new sections or rows within existing sections
- **Backward updates**: earlier phase criteria may be updated when later phases affect them (design-criteria sync)
- **Report mapping**: the test report maps to T1 criteria IDs regardless of which phase introduced them

T1 is a **pure specification** that defines WHAT to test and what "done" looks like. It does NOT track results -- results live exclusively in test reports. T1 contains:

- Criteria ID and description
- Automation type: Automated, Manual, or Pending

It does NOT contain Status, Build, or Notes columns. The separation is deliberate: T1 defines the acceptance criteria; test reports show what actually happened.

Format:

```
| # | Criteria | Automation |
|---|----------|------------|
| G1 | Goals list shows correct columns | Automated |
| WA-PIN | PIN setup on real device | Manual |
```

---

## Test Reports (single source of truth)

[^ toc](#table-of-contents)

Test reports are the **single source of truth** for both automated AND manual test results. They are stored in `docs/test-reports/` and committed to git for history.

After each test run, a report is auto-generated at `docs/test-reports/test-report-YYYY-MM-DD-COMMIT.md`. The report is a proper markdown file that the user edits directly to add manual test results.

The report contains:

- **Table of Contents** with back-links from each section
- **Summary** table with pass/fail counts per tier
- **Criteria Coverage** mapping test methods to T-document criteria IDs
- **All Tests** grouped by project with individual results
- **Failures** with error details
- **Manual Verification** table with Status column -- the user updates this after real-device testing
- **Coverage Notes** with mapping statistics
- **Version History** -- the generator creates v1.0; the user adds rows after manual verification rounds

Workflow:

1. Run tests and generate report (automated results filled in)
2. User tests manual items on real devices
3. User updates Manual Verification table (Status, Tested By, Date, Notes)
4. User adds a Version History row documenting the manual verification round
5. Commit the updated report

Format:

```
# Test Report -- YYYY-MM-DD (commit XXXXXX)

## Table of Contents
## Summary
| Tier | Passed | Failed | Total | Duration |

## Criteria Coverage
| Criteria | Test | Result | Duration |

## All Tests
### PMS.Domain.Tests (24/24 all passed)
| Test | Result | Duration |

## Failures
| Test | Error |

## Manual Verification
| Criteria | Description | Status | Tested By | Date | Notes |

## Coverage Notes
## Version History
| Version | Date | Summary |
```

---

## Test Naming Convention

[^ toc](#table-of-contents)

Tests map to T1 criteria via naming:

- `L1_Login_stores_jwt_in_localStorage` maps to criteria `L1`
- `WA_PIN_setup_with_welcoming_prompt` maps to criteria `WA-PIN`
- `G1_View_goals_table` maps to criteria `G1`

The report generator parses the test method name prefix to extract the criteria ID.

---

## Test Infrastructure

[^ toc](#table-of-contents)

### Fixtures

[^ toc](#table-of-contents)

- **ApiTestFixture**: WebApplicationFactory with in-memory DB, JWT generation (Tier 1)
- **WhatsAppTestFixture**: WebApplicationFactory with CapturingHandler for HTTP interception (Tier 1)
- **PmsFixture**: Real server discovery, Playwright browser lifecycle (Tier 2)
- **MudBlazorTestContext**: bUnit context with MudBlazor services (Tier 1)

### Mocking

[^ toc](#table-of-contents)

- **NSubstitute**: Repository and handler mocking
- **FakeAuthService**: In-memory JWT decode for bUnit tests
- **CapturingHandler**: HTTP message handler that captures outbound calls
- **EF Core InMemory**: Database for integration tests

### Page Objects (Playwright)

[^ toc](#table-of-contents)

One page object per major page: LoginPage, DashboardPage, EmployeeListPage, EmployeeDetailPage, DepartmentListPage, GoalListPage, GoalDetailPage, OrganogramPage, SyncUploadPage. Shared helpers: ClickToEditHelper, MudGridHelper.

---

## Running Tests

[^ toc](#table-of-contents)

```bash
# Tier 1 only (fast, no server needed)
dotnet test --filter "FullyQualifiedName!~Playwright"

# Tier 2 (needs running servers)
dotnet run --project src/PMS.Api &
dotnet run --project src/PMS.Web &
dotnet test tests/PMS.Playwright.Tests

# Generate test report
dotnet test PMS.slnx --filter "FullyQualifiedName!~Playwright" --logger "trx;LogFileName=results.trx" --results-directory TestResults/tier1 --no-build
dotnet run --project scripts/ReportGenerator -- TestResults docs/test-reports/test-report-$(date +%Y-%m-%d)-$(git rev-parse --short HEAD).md $(git rev-parse --short HEAD) $(date +%Y-%m-%d)
```

---

## CI/CD Integration (future)

[^ toc](#table-of-contents)

```
Push -> Tier 1 tests -> Pass? -> Merge
                                   |
                        Nightly: Tier 2 (Playwright)
                                   |
                        Generate report -> store as artifact
```

Tier 1 blocks merge. Tier 2 runs nightly and reports failures. Manual items tracked in test reports.

---

## Principles

[^ toc](#table-of-contents)

1. **Fast feedback**: Tier 1 must complete in under 30 seconds
2. **No flaky tests**: if a test is flaky, fix it or move it to Tier 2
3. **Every new code has tests**: no feature or bugfix without corresponding test coverage
4. **ILogger everywhere**: test failures should have clear log context
5. **Tests map to criteria**: every automated test references a T1 criteria ID
6. **Progressive automation**: manual items are candidates for future automation
7. **Reports are the single source of truth**: test runs generate reports with automated results; users update manual results in the same report. T1 is the pure spec defining what to test.
8. **Design-criteria sync**: every design or code change must identify which acceptance criteria are contradicted (update/remove them) and which new criteria are needed (create them + matching tests). No code ships without corresponding criteria and test coverage.
