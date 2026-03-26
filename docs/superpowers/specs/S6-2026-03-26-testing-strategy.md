# S6 -- Testing Strategy Specification

## Table of Contents

- [Version History](#version-history)
- [Overview](#overview)
- [Test Tiers](#test-tiers)
  - [Tier 1: Fast Gate (every commit)](#tier-1-fast-gate-every-commit)
  - [Tier 2: Full E2E (nightly/on-demand)](#tier-2-full-e2e-nightlyon-demand)
  - [Tier 3: Manual Verification](#tier-3-manual-verification)
- [Acceptance Criteria Documents (T-series)](#acceptance-criteria-documents-t-series)
- [Test Reports (auto-generated)](#test-reports-auto-generated)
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

---

## Overview

[^ toc](#table-of-contents)

The PMS testing strategy uses a tiered approach: fast unit/integration tests gate every commit, full E2E browser tests run nightly/on-demand, and manual verification covers channels that cannot be automated (WhatsApp real device, Excel visual formatting). Each test maps to acceptance criteria in phase-specific T-documents (T1, T2, etc.). An auto-generated test report bridges automated results with acceptance criteria.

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
- **Tracked in T-documents** with "Manual" status and last-tested date

---

## Acceptance Criteria Documents (T-series)

[^ toc](#table-of-contents)

Each phase has its own T-document:

- **T1**: Phase 1 (Foundation + Goals + WhatsApp)
- **T2**: Phase 2 (Performance Reviews) -- future
- **T3**: Phase 3 (Feedback + 360) -- future

T-documents are **human-maintained specifications** defining what to test and what "done" looks like. They are NOT auto-updated by test runs. They include a Build column for recording which build was manually verified.

Format:

```
| # | Criteria | Status | Build | Notes |
```

---

## Test Reports (auto-generated)

[^ toc](#table-of-contents)

After each full test run, a test report is generated at `docs/test-reports/test-report-YYYY-MM-DD-COMMIT.md`.

The report:

- Maps each test method to its T-document criteria ID (via naming convention or attribute)
- Shows pass/fail per test with error details for failures
- Summarizes by tier and category
- Lists manual verification items that could not be automated
- Includes commit hash and timestamp

Format:

```
# Test Report -- YYYY-MM-DD (commit XXXXXX)

## Summary
| Category | Passed | Failed | Manual | Total |
|----------|--------|--------|--------|-------|

## Tier 1: Fast Gate
| Test | Criteria | Result | Duration |

## Tier 2: E2E (Playwright)
| Test | Criteria | Result | Duration |

## Failures
| Test | Criteria | Error |

## Manual Testing Required
| Criteria | Description | Last Tested |
```

---

## Test Naming Convention

[^ toc](#table-of-contents)

Tests map to T-document criteria via naming:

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
dotnet test --logger "trx" --results-directory TestResults
dotnet run --project tools/TestReportGenerator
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

Tier 1 blocks merge. Tier 2 runs nightly and reports failures. Manual items tracked in T-documents.

---

## Principles

[^ toc](#table-of-contents)

1. **Fast feedback**: Tier 1 must complete in under 30 seconds
2. **No flaky tests**: if a test is flaky, fix it or move it to Tier 2
3. **Every new code has tests**: no feature or bugfix without corresponding test coverage
4. **ILogger everywhere**: test failures should have clear log context
5. **Tests map to criteria**: every automated test references a T-document criteria ID
6. **Progressive automation**: manual items are candidates for future automation
7. **Reports, not documents**: test runs generate reports; T-documents are human-maintained specs
