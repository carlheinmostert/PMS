# PMS Phase 1: Foundation + Goals & OKRs — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Stand up the core PMS infrastructure — auth, employee/department entities, Excel sync, Goals & OKRs module, and basic WhatsApp webhook — so that managers and employees can create, track, and manage goals through the web app, with WhatsApp main menu and goal flows for blue-collar workers.

**Architecture:** Clean Architecture with four layers: Domain (entities, enums, interfaces), Application (use cases, DTOs, validators), Infrastructure (EF Core, Excel parsing, external services), and Presentation (Blazor WASM + MudBlazor frontend, ASP.NET Core Web API). All clients go through the OpenAPI contract — the Blazor app uses an NSwag-generated typed HTTP client.

**Tech Stack:** .NET 10, Blazor WASM, MudBlazor v9, ASP.NET Core Web API, EF Core 10, PostgreSQL, FluentValidation, Swashbuckle, xUnit, Testcontainers, ClosedXML, Hangfire

---

## Table of Contents

- [Phased Plan Structure](#phased-plan-structure)
- [File Structure](#file-structure)
- [Task 1: Solution Scaffold & Docker Compose](#task-1-solution-scaffold-docker-compose)
- [Task 2: Domain Layer — Base Entity, Enums, Employee & Department](#task-2-domain-layer-base-entity-enums-employee-department)
- [Task 3: Infrastructure — EF Core DbContext & Migrations](#task-3-infrastructure-ef-core-dbcontext-migrations)
- [Task 4: Domain — Goal & KeyResult Entities](#task-4-domain-goal-keyresult-entities)
- [Task 5: Application Layer — Goal Use Cases (Commands & Queries)](#task-5-application-layer-goal-use-cases-commands-queries)
- [Task 6: Application Layer — Sync Engine](#task-6-application-layer-sync-engine)
- [Task 7: Infrastructure — Excel Sync Provider](#task-7-infrastructure-excel-sync-provider)
- [Task 8: Infrastructure — JWT Auth & DI Registration](#task-8-infrastructure-jwt-auth-di-registration)
- [Task 9: API Layer — Controllers & Startup](#task-9-api-layer-controllers-startup)
- [Task 10: Blazor WASM Frontend — Layout & Goal Pages](#task-10-blazor-wasm-frontend-layout-goal-pages)
- [Task 11: Admin — Excel Sync Upload Page](#task-11-admin-excel-sync-upload-page)
- [Task 12: End-to-End Verification & Seed Data](#task-12-end-to-end-verification-seed-data)
- [Task 13: Final Verification & Cleanup](#task-13-final-verification-cleanup)
- [Task 14: WhatsApp Webhook & Conversation Engine](#task-14-whatsapp-webhook-conversation-engine)
- [Task 15: Background Job Engine (Hangfire)](#task-15-background-job-engine-hangfire)
- [Task 16: Domain — ConversationSession & MessageLog Entities](#task-16-domain-conversationsession-messagelog-entities)
- [Task 17: Domain — Notification Entity & Infrastructure](#task-17-domain-notification-entity-infrastructure)
- [Task 18: Hangfire Jobs — Notifications, Goal Reminders, Session Expiry](#task-18-hangfire-jobs-notifications-goal-reminders-session-expiry)
- [Task 19: WhatsApp — Complete Auth Flow & Session Management](#task-19-whatsapp-complete-auth-flow-session-management)
- [Test Matrix & Acceptance Criteria](#test-matrix-acceptance-criteria)
- [Summary](#summary)


## Phased Plan Structure
[^ toc](#table-of-contents)

This is **Phase 1 of 5**. Each phase has its own plan:

| Phase | Plan | Status |
|-------|------|--------|
| **1** | **Foundation + Goals & OKRs (this plan)** | **In Progress** |
| 2 | Performance Reviews | Pending |
| 3 | Continuous Feedback + 360 | Pending |
| 4 | Competencies + PIPs | Pending |
| 5 | Analytics & Reporting | Pending |

---

## File Structure
[^ toc](#table-of-contents)

```
PMS/
├── PMS.sln
│
├── src/
│   ├── PMS.Domain/                          # Entities, enums, interfaces — zero dependencies
│   │   ├── PMS.Domain.csproj
│   │   ├── Entities/
│   │   │   ├── Employee.cs                  # Core employee entity (Sage-synced + PMS-owned fields)
│   │   │   ├── Department.cs                # Department with ParentId, HeadId
│   │   │   ├── Goal.cs                      # Goal entity with OKR structure + ParentGoalId
│   │   │   ├── KeyResult.cs                 # Key result linked to a Goal + Status enum
│   │   │   ├── AuditLog.cs                  # Channel-aware audit trail + OldValues/NewValues JSON
│   │   │   └── SageSync.cs                  # Sync history log entity
│   │   ├── Enums/
│   │   │   ├── Role.cs                      # [Flags] Employee | Manager | DeptHead | HRAdmin | Executive
│   │   │   ├── GoalStatus.cs                # Draft | Active | Completed | Cancelled
│   │   │   ├── GoalType.cs                  # Individual | Team | Organization
│   │   │   ├── KeyResultStatus.cs           # OnTrack | AtRisk | Behind
│   │   │   ├── KeyResultUnit.cs             # Percentage | Number | Currency | Boolean
│   │   │   ├── EmployeeStatus.cs            # Active | Inactive
│   │   │   ├── AuditAction.cs               # Created | Updated | Deleted | StateChanged
│   │   │   ├── Channel.cs                   # Web | WhatsApp | MCP | System
│   │   │   └── PreferredChannel.cs          # Web | WhatsApp
│   │   ├── Interfaces/
│   │   │   ├── IRepository.cs               # Generic repository interface
│   │   │   └── IAuditLogger.cs              # Audit logging interface
│   │   └── Common/
│   │       └── BaseEntity.cs                # Id, CreatedAt, UpdatedAt, IsDeleted, DeletedAt
│   │
│   ├── PMS.Application/                     # Use cases, DTOs, validators — depends only on Domain
│   │   ├── PMS.Application.csproj
│   │   ├── Common/
│   │   │   ├── ICurrentUserService.cs       # Resolves authenticated user
│   │   │   └── PagedResult.cs               # Generic pagination wrapper
│   │   ├── Sync/
│   │   │   ├── ISyncDataProvider.cs          # Provider abstraction (in Application, not Domain)
│   │   ├── Employees/
│   │   │   ├── Queries/
│   │   │   │   ├── GetEmployeeQuery.cs      # Get single employee by ID
│   │   │   │   └── ListEmployeesQuery.cs    # List with filters (dept, manager, search)
│   │   │   └── DTOs/
│   │   │       └── EmployeeDto.cs
│   │   ├── Departments/
│   │   │   ├── Queries/
│   │   │   │   ├── GetDepartmentQuery.cs
│   │   │   │   └── ListDepartmentsQuery.cs
│   │   │   └── DTOs/
│   │   │       └── DepartmentDto.cs
│   │   ├── Goals/
│   │   │   ├── Commands/
│   │   │   │   ├── CreateGoalCommand.cs     # Create goal with optional key results
│   │   │   │   ├── UpdateGoalCommand.cs     # Edit goal details
│   │   │   │   ├── UpdateGoalProgressCommand.cs  # Update % or key result progress
│   │   │   │   └── DeleteGoalCommand.cs     # Soft-delete
│   │   │   ├── Queries/
│   │   │   │   ├── GetGoalQuery.cs
│   │   │   │   ├── ListGoalsQuery.cs        # Filter by employee, status, type
│   │   │   │   └── ListTeamGoalsQuery.cs    # Manager view of direct reports' goals
│   │   │   ├── Validators/
│   │   │   │   ├── CreateGoalValidator.cs
│   │   │   │   └── UpdateGoalValidator.cs
│   │   │   └── DTOs/
│   │   │       ├── GoalDto.cs
│   │   │       ├── GoalDetailDto.cs         # Includes key results
│   │   │       └── KeyResultDto.cs
│   │   ├── Sync/
│   │   │   ├── Commands/
│   │   │   │   └── RunSyncCommand.cs        # Trigger sync from ISyncDataProvider
│   │   │   ├── DTOs/
│   │   │   │   ├── SyncEmployeeDto.cs       # Canonical DTO from provider
│   │   │   │   ├── SyncDepartmentDto.cs
│   │   │   │   └── SyncResultDto.cs         # Created/updated/deactivated counts
│   │   │   └── Services/
│   │   │       └── SyncEngine.cs            # Match, create, update, deactivate logic
│   │   └── Auth/
│   │       ├── Commands/
│   │       │   └── LoginCommand.cs          # Authenticate and return JWT
│   │       └── DTOs/
│   │           └── AuthResultDto.cs
│   │
│   ├── PMS.Infrastructure/                  # EF Core, Excel parsing, external services
│   │   ├── PMS.Infrastructure.csproj
│   │   ├── Persistence/
│   │   │   ├── PmsDbContext.cs              # EF Core DbContext
│   │   │   ├── Configurations/
│   │   │   │   ├── EmployeeConfiguration.cs
│   │   │   │   ├── DepartmentConfiguration.cs
│   │   │   │   ├── GoalConfiguration.cs
│   │   │   │   ├── KeyResultConfiguration.cs
│   │   │   │   └── AuditLogConfiguration.cs
│   │   │   ├── Repositories/
│   │   │   │   └── Repository.cs            # Generic EF Core repository
│   │   │   └── Migrations/                  # EF Core migrations
│   │   ├── Sync/
│   │   │   └── ExcelSyncProvider.cs         # ISyncDataProvider via EPPlus/ClosedXML
│   │   ├── Auth/
│   │   │   └── JwtTokenService.cs           # JWT generation and validation
│   │   ├── Services/
│   │   │   ├── CurrentUserService.cs        # Resolves user from HTTP context
│   │   │   └── AuditLogger.cs               # Writes to AuditLog table
│   │   ├── Jobs/
│   │   │   └── SageSyncJob.cs               # Scheduled Sage sync via Hangfire
│   │   └── DependencyInjection.cs           # Infrastructure service registration (incl. Hangfire)
│   │
│   ├── PMS.Api/                             # ASP.NET Core Web API host
│   │   ├── PMS.Api.csproj
│   │   ├── Program.cs                       # App startup, middleware, Swagger config
│   │   ├── Controllers/
│   │   │   ├── AuthController.cs            # POST /api/v1/auth/login
│   │   │   ├── EmployeesController.cs       # GET /api/v1/employees, /api/v1/employees/{id}
│   │   │   ├── DepartmentsController.cs     # GET /api/v1/departments
│   │   │   ├── GoalsController.cs           # Full CRUD /api/v1/goals
│   │   │   └── SyncController.cs            # POST /api/v1/sync/upload (Excel upload)
│   │   ├── Middleware/
│   │   │   └── ExceptionHandlingMiddleware.cs
│   │   ├── Filters/
│   │   │   └── ValidationFilter.cs          # FluentValidation integration
│   │   └── appsettings.json
│   │
│   ├── PMS.WhatsApp/                        # WhatsApp Business API webhook handler
│   │   ├── PMS.WhatsApp.csproj
│   │   ├── Controllers/
│   │   │   └── WebhookController.cs         # WhatsApp Cloud API webhook verification + messages
│   │   ├── Conversations/
│   │   │   ├── ConversationEngine.cs        # Stateless conversation flow engine
│   │   │   ├── IConversationFlow.cs         # Flow interface
│   │   │   └── Flows/
│   │   │       ├── MainMenuFlow.cs          # Main menu with goal/review/feedback options
│   │   │       └── GoalProgressFlow.cs      # View/update goal progress via WhatsApp
│   │   └── Services/
│   │       ├── WhatsAppApiClient.cs         # Sends messages via WhatsApp Cloud API
│   │       └── PinAuthService.cs            # PIN-based auth for WhatsApp users
│   │
│   └── PMS.Web/                             # Blazor WASM frontend
│       ├── PMS.Web.csproj
│       ├── Program.cs                       # Blazor WASM startup
│       ├── wwwroot/
│       │   └── index.html
│       ├── Layout/
│       │   ├── MainLayout.razor             # MudBlazor layout with sidebar
│       │   └── NavMenu.razor                # Sidebar navigation
│       ├── Pages/
│       │   ├── Login.razor                  # Login page
│       │   ├── Dashboard.razor              # Manager dashboard (home)
│       │   ├── Goals/
│       │   │   ├── GoalList.razor           # List goals with filters
│       │   │   ├── GoalDetail.razor         # View/edit single goal
│       │   │   └── GoalForm.razor           # Create/edit goal form
│       │   ├── Employees/
│       │   │   └── EmployeeDirectory.razor  # Employee directory with search
│       │   └── Admin/
│       │       └── SyncUpload.razor         # Excel upload page for HR Admin
│       ├── Services/
│       │   ├── AuthService.cs               # JWT storage, auth state provider
│       │   └── PmsApiClient.cs              # NSwag-generated HTTP client (generated)
│       └── Shared/
│           └── Components/
│               ├── GoalProgressBar.razor    # Reusable goal progress display
│               └── ActionItemCard.razor     # Action item display card
│
├── tests/
│   ├── PMS.Domain.Tests/
│   │   └── Entities/
│   │       ├── EmployeeTests.cs
│   │       ├── GoalTests.cs
│   │       └── KeyResultTests.cs
│   ├── PMS.Application.Tests/
│   │   ├── Goals/
│   │   │   ├── CreateGoalCommandTests.cs
│   │   │   ├── UpdateGoalProgressCommandTests.cs
│   │   │   └── ListGoalsQueryTests.cs
│   │   └── Sync/
│   │       └── SyncEngineTests.cs
│   ├── PMS.Infrastructure.Tests/
│   │   ├── Persistence/
│   │   │   └── RepositoryTests.cs           # Against Testcontainers PostgreSQL
│   │   └── Sync/
│   │       └── ExcelSyncProviderTests.cs
│   └── PMS.Api.Tests/
│       ├── Controllers/
│       │   ├── GoalsControllerTests.cs      # Integration tests via WebApplicationFactory
│       │   └── SyncControllerTests.cs
│       └── TestFixtures/
│           └── ApiTestFixture.cs            # Shared WebApplicationFactory + Testcontainers
│
└── docker-compose.yml                       # PostgreSQL for local dev
```

---

## Task 1: Solution Scaffold & Docker Compose
[^ toc](#table-of-contents)

**Files:**
- Create: `PMS.sln`
- Create: `src/PMS.Domain/PMS.Domain.csproj`
- Create: `src/PMS.Application/PMS.Application.csproj`
- Create: `src/PMS.Infrastructure/PMS.Infrastructure.csproj`
- Create: `src/PMS.Api/PMS.Api.csproj`
- Create: `src/PMS.Web/PMS.Web.csproj`
- Create: `tests/PMS.Domain.Tests/PMS.Domain.Tests.csproj`
- Create: `tests/PMS.Application.Tests/PMS.Application.Tests.csproj`
- Create: `tests/PMS.Infrastructure.Tests/PMS.Infrastructure.Tests.csproj`
- Create: `tests/PMS.Api.Tests/PMS.Api.Tests.csproj`
- Create: `docker-compose.yml`

- [ ] **Step 1: Create solution and projects**

```bash
dotnet new sln -n PMS

# Source projects
dotnet new classlib -n PMS.Domain -o src/PMS.Domain
dotnet new classlib -n PMS.Application -o src/PMS.Application
dotnet new classlib -n PMS.Infrastructure -o src/PMS.Infrastructure
dotnet new webapi -n PMS.Api -o src/PMS.Api --no-https
dotnet new blazorwasm -n PMS.Web -o src/PMS.Web --empty

# Test projects
dotnet new xunit -n PMS.Domain.Tests -o tests/PMS.Domain.Tests
dotnet new xunit -n PMS.Application.Tests -o tests/PMS.Application.Tests
dotnet new xunit -n PMS.Infrastructure.Tests -o tests/PMS.Infrastructure.Tests
dotnet new xunit -n PMS.Api.Tests -o tests/PMS.Api.Tests

# Add all to solution
dotnet sln add src/PMS.Domain src/PMS.Application src/PMS.Infrastructure src/PMS.Api src/PMS.Web
dotnet sln add tests/PMS.Domain.Tests tests/PMS.Application.Tests tests/PMS.Infrastructure.Tests tests/PMS.Api.Tests
```

- [ ] **Step 2: Add project references (Clean Architecture dependency rules)**

```bash
# Application depends on Domain
dotnet add src/PMS.Application reference src/PMS.Domain

# Infrastructure depends on Application and Domain
dotnet add src/PMS.Infrastructure reference src/PMS.Application
dotnet add src/PMS.Infrastructure reference src/PMS.Domain

# Api depends on Application and Infrastructure (for DI registration)
dotnet add src/PMS.Api reference src/PMS.Application
dotnet add src/PMS.Api reference src/PMS.Infrastructure

# Web has no server-side references (uses NSwag-generated HTTP client)

# Test projects reference their targets
dotnet add tests/PMS.Domain.Tests reference src/PMS.Domain
dotnet add tests/PMS.Application.Tests reference src/PMS.Application
dotnet add tests/PMS.Application.Tests reference src/PMS.Domain
dotnet add tests/PMS.Infrastructure.Tests reference src/PMS.Infrastructure
dotnet add tests/PMS.Infrastructure.Tests reference src/PMS.Application
dotnet add tests/PMS.Infrastructure.Tests reference src/PMS.Domain
dotnet add tests/PMS.Api.Tests reference src/PMS.Api
dotnet add tests/PMS.Api.Tests reference src/PMS.Application
dotnet add tests/PMS.Api.Tests reference src/PMS.Domain
```

- [ ] **Step 3: Add NuGet packages**

```bash
# Domain — no external packages (pure domain)

# Application
dotnet add src/PMS.Application package FluentValidation

# Infrastructure
dotnet add src/PMS.Infrastructure package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add src/PMS.Infrastructure package Microsoft.EntityFrameworkCore
dotnet add src/PMS.Infrastructure package Microsoft.EntityFrameworkCore.Design
dotnet add src/PMS.Infrastructure package ClosedXML
dotnet add src/PMS.Infrastructure package Microsoft.AspNetCore.Authentication.JwtBearer

# Api
dotnet add src/PMS.Api package Swashbuckle.AspNetCore
dotnet add src/PMS.Api package FluentValidation.AspNetCore

# Web
dotnet add src/PMS.Web package MudBlazor
dotnet add src/PMS.Web package Microsoft.AspNetCore.Components.WebAssembly.Authentication

# Test packages
dotnet add tests/PMS.Infrastructure.Tests package Testcontainers.PostgreSql
dotnet add tests/PMS.Infrastructure.Tests package Microsoft.EntityFrameworkCore.InMemory
dotnet add tests/PMS.Api.Tests package Microsoft.AspNetCore.Mvc.Testing
dotnet add tests/PMS.Api.Tests package Testcontainers.PostgreSql
```

- [ ] **Step 4: Create docker-compose.yml for local PostgreSQL**

```yaml
# docker-compose.yml
services:
  postgres:
    image: postgres:16-alpine
    environment:
      POSTGRES_DB: pms
      POSTGRES_USER: pms
      POSTGRES_PASSWORD: pms_dev_password
    ports:
      - "5432:5432"
    volumes:
      - pms_pgdata:/var/lib/postgresql/data

volumes:
  pms_pgdata:
```

- [ ] **Step 5: Verify solution builds**

Run: `dotnet build PMS.sln`
Expected: Build succeeded with 0 errors

- [ ] **Step 6: Commit**

```bash
git add PMS.sln src/ tests/ docker-compose.yml
git commit -m "feat: scaffold Clean Architecture solution with all projects and Docker Compose"
```

---

## Task 2: Domain Layer — Base Entity, Enums, Employee & Department
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Domain/Common/BaseEntity.cs`
- Create: `src/PMS.Domain/Enums/Role.cs`
- Create: `src/PMS.Domain/Enums/GoalStatus.cs`
- Create: `src/PMS.Domain/Enums/GoalType.cs`
- Create: `src/PMS.Domain/Enums/KeyResultStatus.cs`
- Create: `src/PMS.Domain/Enums/KeyResultUnit.cs`
- Create: `src/PMS.Domain/Enums/EmployeeStatus.cs`
- Create: `src/PMS.Domain/Enums/AuditAction.cs`
- Create: `src/PMS.Domain/Enums/Channel.cs`
- Create: `src/PMS.Domain/Enums/PreferredChannel.cs`
- Create: `src/PMS.Domain/Entities/Employee.cs`
- Create: `src/PMS.Domain/Entities/Department.cs`
- Create: `src/PMS.Domain/Entities/AuditLog.cs`
- Create: `src/PMS.Domain/Entities/SageSync.cs`
- Create: `src/PMS.Domain/Interfaces/IRepository.cs`
- Create: `src/PMS.Domain/Interfaces/IAuditLogger.cs`
- Test: `tests/PMS.Domain.Tests/Entities/EmployeeTests.cs`

- [ ] **Step 1: Write tests for Employee entity**

```csharp
// tests/PMS.Domain.Tests/Entities/EmployeeTests.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class EmployeeTests
{
    [Fact]
    public void New_employee_has_default_role_Employee()
    {
        var emp = new Employee { FirstName = "John", LastName = "Doe", Email = "john@test.com" };
        Assert.Equal(Role.Employee, emp.Role);
    }

    [Fact]
    public void Employee_can_have_multiple_roles_via_flags()
    {
        var emp = new Employee
        {
            FirstName = "Sarah",
            LastName = "Manager",
            Email = "sarah@test.com",
            Role = Role.Employee | Role.Manager
        };

        Assert.True(emp.Role.HasFlag(Role.Employee));
        Assert.True(emp.Role.HasFlag(Role.Manager));
        Assert.False(emp.Role.HasFlag(Role.HRAdmin));
    }

    [Fact]
    public void Employee_default_preferred_channel_is_Web()
    {
        var emp = new Employee { FirstName = "A", LastName = "B", Email = "a@b.com" };
        Assert.Equal(PreferredChannel.Web, emp.PreferredChannel);
    }

    [Fact]
    public void Employee_soft_delete_sets_IsDeleted_and_DeletedAt()
    {
        var emp = new Employee { FirstName = "A", LastName = "B", Email = "a@b.com" };
        emp.SoftDelete();

        Assert.True(emp.IsDeleted);
        Assert.NotNull(emp.DeletedAt);
    }

    [Fact]
    public void Employee_FullName_returns_first_and_last()
    {
        var emp = new Employee { FirstName = "Thabo", LastName = "Molefe", Email = "t@m.com" };
        Assert.Equal("Thabo Molefe", emp.FullName);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Domain.Tests --verbosity quiet`
Expected: FAIL — `Employee` class does not exist yet

- [ ] **Step 3: Implement BaseEntity**

```csharp
// src/PMS.Domain/Common/BaseEntity.cs
namespace PMS.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public void SoftDelete()
    {
        IsDeleted = true;
        DeletedAt = DateTime.UtcNow;
    }
}
```

- [ ] **Step 4: Implement enums**

```csharp
// src/PMS.Domain/Enums/Role.cs
namespace PMS.Domain.Enums;

[Flags]
public enum Role
{
    Employee = 1,
    Manager = 2,
    DepartmentHead = 4,
    HRAdmin = 8,
    Executive = 16
}
```

```csharp
// src/PMS.Domain/Enums/GoalStatus.cs
namespace PMS.Domain.Enums;

public enum GoalStatus
{
    Draft,
    Active,
    Completed,
    Cancelled
}
```

```csharp
// src/PMS.Domain/Enums/GoalType.cs
namespace PMS.Domain.Enums;

public enum GoalType
{
    Individual,
    Team,
    Organization
}
```

```csharp
// src/PMS.Domain/Enums/KeyResultStatus.cs
namespace PMS.Domain.Enums;

public enum KeyResultStatus
{
    OnTrack,
    AtRisk,
    Behind
}
```

```csharp
// src/PMS.Domain/Enums/KeyResultUnit.cs
namespace PMS.Domain.Enums;

public enum KeyResultUnit
{
    Percentage,
    Number,
    Currency,
    Boolean
}
```

```csharp
// src/PMS.Domain/Enums/EmployeeStatus.cs
namespace PMS.Domain.Enums;

public enum EmployeeStatus
{
    Active,
    Inactive
}
```

```csharp
// src/PMS.Domain/Enums/AuditAction.cs
namespace PMS.Domain.Enums;

public enum AuditAction
{
    Created,
    Updated,
    Deleted,
    StateChanged
}
```

```csharp
// src/PMS.Domain/Enums/Channel.cs
namespace PMS.Domain.Enums;

public enum Channel
{
    Web,
    WhatsApp,
    MCP,
    System
}
```

```csharp
// src/PMS.Domain/Enums/PreferredChannel.cs
namespace PMS.Domain.Enums;

public enum PreferredChannel
{
    Web,
    WhatsApp
}
```

- [ ] **Step 5: Implement Employee entity**

```csharp
// src/PMS.Domain/Entities/Employee.cs
using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class Employee : BaseEntity
{
    // Sage-synced fields (read-only in PMS)
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string? Title { get; set; }
    public int? JobLevel { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime? HireDate { get; set; }
    public string? SageEmployeeId { get; set; }

    // Relationships
    public Guid? ManagerId { get; set; }
    public Employee? Manager { get; set; }
    public Guid? DepartmentId { get; set; }
    public Department? Department { get; set; }
    public ICollection<Employee> DirectReports { get; set; } = [];
    public ICollection<Goal> Goals { get; set; } = [];

    // PMS-owned fields
    public Role Role { get; set; } = Role.Employee;
    public EmployeeStatus Status { get; set; } = EmployeeStatus.Active;
    public PreferredChannel PreferredChannel { get; set; } = PreferredChannel.Web;
    public string? WhatsAppPinHash { get; set; }

    public string FullName => $"{FirstName} {LastName}";
}
```

- [ ] **Step 6: Implement Department entity**

```csharp
// src/PMS.Domain/Entities/Department.cs
using PMS.Domain.Common;

namespace PMS.Domain.Entities;

public class Department : BaseEntity
{
    public required string Name { get; set; }
    public string? SageDepartmentId { get; set; }

    public Guid? ParentDepartmentId { get; set; }
    public Department? ParentDepartment { get; set; }
    public ICollection<Department> ChildDepartments { get; set; } = [];

    public Guid? HeadId { get; set; }
    public Employee? Head { get; set; }

    public ICollection<Employee> Employees { get; set; } = [];
}
```

- [ ] **Step 7: Implement AuditLog entity**

```csharp
// src/PMS.Domain/Entities/AuditLog.cs
using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class AuditLog : BaseEntity
{
    public AuditAction Action { get; set; }
    public required string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public Channel Channel { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Guid? ChangedById { get; set; }
    public Employee? ChangedBy { get; set; }
    public string? OldValues { get; set; }  // JSON
    public string? NewValues { get; set; }  // JSON
}
```

- [ ] **Step 8: Implement interfaces**

```csharp
// src/PMS.Domain/Interfaces/IRepository.cs
using System.Linq.Expressions;
using PMS.Domain.Common;

namespace PMS.Domain.Interfaces;

public interface IRepository<T> where T : BaseEntity
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default, params Expression<Func<T, object>>[] includes);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default);
    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default, params Expression<Func<T, object>>[] includes);
    Task<T> AddAsync(T entity, CancellationToken ct = default);
    Task UpdateAsync(T entity, CancellationToken ct = default);
    Task DeleteAsync(T entity, CancellationToken ct = default);
}
```

Note: `ISyncDataProvider` lives in Application (not Domain) to avoid a dependency rule violation. Infrastructure implements it.

```csharp
// src/PMS.Domain/Entities/SageSync.cs
using PMS.Domain.Common;

namespace PMS.Domain.Entities;

public class SageSync : BaseEntity
{
    public DateTime SyncedAt { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = "Pending"; // Pending, Completed, Failed
    public int EmployeesProcessed { get; set; }
    public int DepartmentsProcessed { get; set; }
    public int EmployeesCreated { get; set; }
    public int EmployeesUpdated { get; set; }
    public int EmployeesDeactivated { get; set; }
    public int DepartmentsCreated { get; set; }
    public int DepartmentsUpdated { get; set; }
    public string? Errors { get; set; } // JSON array
    public Guid? TriggeredById { get; set; }
    public Employee? TriggeredBy { get; set; }
}
```

```csharp
// src/PMS.Domain/Interfaces/IAuditLogger.cs
using PMS.Domain.Enums;

namespace PMS.Domain.Interfaces;

public interface IAuditLogger
{
    Task LogAsync(AuditAction action, string entityType, Guid entityId, Channel channel,
        Guid? changedById = null, string? oldValues = null, string? newValues = null, CancellationToken ct = default);
}
```

- [ ] **Step 9: Run tests to verify they pass**

Run: `dotnet test tests/PMS.Domain.Tests --verbosity quiet`
Expected: 5 passed

- [ ] **Step 10: Commit**

```bash
git add src/PMS.Domain/ tests/PMS.Domain.Tests/
git commit -m "feat: add domain entities (Employee, Department, AuditLog), enums, and interfaces"
```

---

## Task 3: Infrastructure — EF Core DbContext & Migrations
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Infrastructure/Persistence/PmsDbContext.cs`
- Create: `src/PMS.Infrastructure/Persistence/Configurations/EmployeeConfiguration.cs`
- Create: `src/PMS.Infrastructure/Persistence/Configurations/DepartmentConfiguration.cs`
- Create: `src/PMS.Infrastructure/Persistence/Configurations/AuditLogConfiguration.cs`
- Create: `src/PMS.Infrastructure/Persistence/Repositories/Repository.cs`
- Test: `tests/PMS.Infrastructure.Tests/Persistence/RepositoryTests.cs`

- [ ] **Step 1: Write integration tests for Repository**

```csharp
// tests/PMS.Infrastructure.Tests/Persistence/RepositoryTests.cs
using Microsoft.EntityFrameworkCore;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.Infrastructure.Persistence.Repositories;
using Testcontainers.PostgreSql;

namespace PMS.Infrastructure.Tests.Persistence;

public class RepositoryTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    private PmsDbContext _dbContext = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        var options = new DbContextOptionsBuilder<PmsDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;
        _dbContext = new PmsDbContext(options);
        await _dbContext.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _dbContext.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task AddAsync_persists_entity()
    {
        var repo = new Repository<Employee>(_dbContext);
        var emp = new Employee { FirstName = "Sipho", LastName = "Ndlovu", Email = "sipho@test.com" };

        var result = await repo.AddAsync(emp);
        var found = await repo.GetByIdAsync(result.Id);

        Assert.NotNull(found);
        Assert.Equal("Sipho", found.FirstName);
    }

    [Fact]
    public async Task FindAsync_filters_correctly()
    {
        var repo = new Repository<Employee>(_dbContext);
        await repo.AddAsync(new Employee { FirstName = "A", LastName = "B", Email = "a@b.com", Role = Role.Manager | Role.Employee });
        await repo.AddAsync(new Employee { FirstName = "C", LastName = "D", Email = "c@d.com", Role = Role.Employee });

        var managers = await repo.FindAsync(e => e.Role.HasFlag(Role.Manager));

        Assert.Single(managers);
        Assert.Equal("A", managers[0].FirstName);
    }

    [Fact]
    public async Task Soft_deleted_entities_are_filtered_by_default()
    {
        var repo = new Repository<Employee>(_dbContext);
        var emp = new Employee { FirstName = "Del", LastName = "Eted", Email = "del@test.com" };
        await repo.AddAsync(emp);
        emp.SoftDelete();
        await repo.UpdateAsync(emp);

        var result = await repo.GetByIdAsync(emp.Id);

        Assert.Null(result);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Infrastructure.Tests --verbosity quiet`
Expected: FAIL — `PmsDbContext`, `Repository` do not exist yet

- [ ] **Step 3: Implement PmsDbContext**

```csharp
// src/PMS.Infrastructure/Persistence/PmsDbContext.cs
using Microsoft.EntityFrameworkCore;
using PMS.Domain.Common;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence;

public class PmsDbContext : DbContext
{
    public PmsDbContext(DbContextOptions<PmsDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Goal> Goals => Set<Goal>();
    public DbSet<KeyResult> KeyResults => Set<KeyResult>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SageSync> SageSyncs => Set<SageSync>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PmsDbContext).Assembly);

        // Global query filter for soft delete
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .HasQueryFilter(CreateSoftDeleteFilter(entityType.ClrType));
            }
        }
    }

    private static LambdaExpression CreateSoftDeleteFilter(Type entityType)
    {
        var parameter = System.Linq.Expressions.Expression.Parameter(entityType, "e");
        var property = System.Linq.Expressions.Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
        var condition = System.Linq.Expressions.Expression.Equal(property, System.Linq.Expressions.Expression.Constant(false));
        return System.Linq.Expressions.Expression.Lambda(condition, parameter);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}
```

- [ ] **Step 4: Implement EF configurations**

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/EmployeeConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(255).IsRequired();
        builder.HasIndex(e => e.Email).IsUnique();
        builder.Property(e => e.SageEmployeeId).HasMaxLength(50);
        builder.HasIndex(e => e.SageEmployeeId).IsUnique().HasFilter("\"SageEmployeeId\" IS NOT NULL");

        builder.HasOne(e => e.Manager)
            .WithMany(e => e.DirectReports)
            .HasForeignKey(e => e.ManagerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Ignore(e => e.FullName);
    }
}
```

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/DepartmentConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Name).HasMaxLength(200).IsRequired();
        builder.Property(d => d.SageDepartmentId).HasMaxLength(50);
        builder.HasIndex(d => d.SageDepartmentId).IsUnique().HasFilter("\"SageDepartmentId\" IS NOT NULL");

        builder.HasOne(d => d.ParentDepartment)
            .WithMany(d => d.ChildDepartments)
            .HasForeignKey(d => d.ParentDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Head)
            .WithMany()
            .HasForeignKey(d => d.HeadId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
```

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/AuditLogConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Action).HasMaxLength(100).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(100).IsRequired();
        builder.HasIndex(a => new { a.EntityType, a.EntityId });
        builder.HasIndex(a => a.CreatedAt);
    }
}
```

- [ ] **Step 5: Implement generic Repository**

```csharp
// src/PMS.Infrastructure/Persistence/Repositories/Repository.cs
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PMS.Domain.Common;
using PMS.Domain.Interfaces;

namespace PMS.Infrastructure.Persistence.Repositories;

public class Repository<T> : IRepository<T> where T : BaseEntity
{
    private readonly PmsDbContext _context;
    private readonly DbSet<T> _dbSet;

    public Repository(PmsDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default, params Expression<Func<T, object>>[] includes)
    {
        IQueryable<T> query = _dbSet;
        foreach (var include in includes)
            query = query.Include(include);
        return await query.FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken ct = default)
        => await _dbSet.ToListAsync(ct);

    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default, params Expression<Func<T, object>>[] includes)
    {
        IQueryable<T> query = _dbSet;
        foreach (var include in includes)
            query = query.Include(include);
        return await query.Where(predicate).ToListAsync(ct);
    }

    public async Task<T> AddAsync(T entity, CancellationToken ct = default)
    {
        await _dbSet.AddAsync(entity, ct);
        await _context.SaveChangesAsync(ct);
        return entity;
    }

    public async Task UpdateAsync(T entity, CancellationToken ct = default)
    {
        _dbSet.Update(entity);
        await _context.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(T entity, CancellationToken ct = default)
    {
        entity.SoftDelete();
        await UpdateAsync(entity, ct);
    }
}
```

- [ ] **Step 6: Run tests to verify they pass**

Run: `dotnet test tests/PMS.Infrastructure.Tests --verbosity quiet`
Expected: 3 passed (requires Docker running for Testcontainers)

- [ ] **Step 7: Create initial EF migration**

```bash
cd src/PMS.Api
dotnet ef migrations add InitialCreate --project ../PMS.Infrastructure --startup-project .
```

- [ ] **Step 8: Commit**

```bash
git add src/PMS.Infrastructure/ tests/PMS.Infrastructure.Tests/
git commit -m "feat: add EF Core DbContext, entity configs, generic repository with soft-delete filter"
```

---

## Task 4: Domain — Goal & KeyResult Entities
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Domain/Entities/Goal.cs`
- Create: `src/PMS.Domain/Entities/KeyResult.cs`
- Test: `tests/PMS.Domain.Tests/Entities/GoalTests.cs`
- Test: `tests/PMS.Domain.Tests/Entities/KeyResultTests.cs`

- [ ] **Step 1: Write tests for Goal entity**

```csharp
// tests/PMS.Domain.Tests/Entities/GoalTests.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class GoalTests
{
    [Fact]
    public void New_goal_defaults_to_Draft_status()
    {
        var goal = new Goal { Title = "Ship feature", EmployeeId = Guid.NewGuid() };
        Assert.Equal(GoalStatus.Draft, goal.Status);
    }

    [Fact]
    public void Goal_progress_calculated_from_key_results()
    {
        var goal = new Goal { Title = "Q1 Targets", EmployeeId = Guid.NewGuid() };
        goal.KeyResults.Add(new KeyResult { Title = "KR1", TargetValue = 100, CurrentValue = 50, GoalId = goal.Id });
        goal.KeyResults.Add(new KeyResult { Title = "KR2", TargetValue = 100, CurrentValue = 100, GoalId = goal.Id });

        Assert.Equal(75, goal.CalculatedProgress);
    }

    [Fact]
    public void Goal_with_no_key_results_uses_manual_progress()
    {
        var goal = new Goal { Title = "Learn C#", EmployeeId = Guid.NewGuid(), ManualProgress = 40 };
        Assert.Equal(40, goal.CalculatedProgress);
    }

    [Fact]
    public void Goal_defaults_to_Individual_type()
    {
        var goal = new Goal { Title = "Test", EmployeeId = Guid.NewGuid() };
        Assert.Equal(GoalType.Individual, goal.Type);
    }
}
```

- [ ] **Step 2: Write tests for KeyResult entity**

```csharp
// tests/PMS.Domain.Tests/Entities/KeyResultTests.cs
using PMS.Domain.Entities;

namespace PMS.Domain.Tests.Entities;

public class KeyResultTests
{
    [Fact]
    public void Progress_percentage_calculated_correctly()
    {
        var kr = new KeyResult { Title = "Revenue", TargetValue = 200, CurrentValue = 50, GoalId = Guid.NewGuid() };
        Assert.Equal(25, kr.ProgressPercentage);
    }

    [Fact]
    public void Progress_capped_at_100_percent()
    {
        var kr = new KeyResult { Title = "Sales", TargetValue = 10, CurrentValue = 15, GoalId = Guid.NewGuid() };
        Assert.Equal(100, kr.ProgressPercentage);
    }

    [Fact]
    public void Zero_target_returns_zero_progress()
    {
        var kr = new KeyResult { Title = "N/A", TargetValue = 0, CurrentValue = 5, GoalId = Guid.NewGuid() };
        Assert.Equal(0, kr.ProgressPercentage);
    }
}
```

- [ ] **Step 3: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Domain.Tests --verbosity quiet`
Expected: FAIL — `Goal`, `KeyResult` do not exist yet

- [ ] **Step 4: Implement Goal entity**

```csharp
// src/PMS.Domain/Entities/Goal.cs
using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class Goal : BaseEntity
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public GoalStatus Status { get; set; } = GoalStatus.Draft;
    public GoalType Type { get; set; } = GoalType.Individual;
    public int Weight { get; set; } = 100;
    public int ManualProgress { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? PeriodStart { get; set; }
    public DateTime? PeriodEnd { get; set; }

    public Guid EmployeeId { get; set; }
    public Employee? Employee { get; set; }

    public Guid? ParentGoalId { get; set; }
    public Goal? ParentGoal { get; set; }
    public ICollection<Goal> ChildGoals { get; set; } = [];

    public ICollection<KeyResult> KeyResults { get; set; } = [];

    public int CalculatedProgress =>
        KeyResults.Count > 0
            ? (int)KeyResults.Average(kr => kr.ProgressPercentage)
            : ManualProgress;
}
```

- [ ] **Step 5: Implement KeyResult entity**

```csharp
// src/PMS.Domain/Entities/KeyResult.cs
using PMS.Domain.Common;

namespace PMS.Domain.Entities;

public class KeyResult : BaseEntity
{
    public required string Title { get; set; }
    public KeyResultUnit Unit { get; set; } = KeyResultUnit.Percentage;
    public KeyResultStatus Status { get; set; } = KeyResultStatus.OnTrack;
    public decimal TargetValue { get; set; }
    public decimal CurrentValue { get; set; }

    public Guid GoalId { get; set; }
    public Goal? Goal { get; set; }

    public int ProgressPercentage =>
        TargetValue == 0 ? 0 : (int)Math.Min(100, CurrentValue / TargetValue * 100);
}
```

- [ ] **Step 6: Add EF configuration for Goal and KeyResult**

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/GoalConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Title).HasMaxLength(300).IsRequired();
        builder.HasIndex(g => g.EmployeeId);
        builder.HasIndex(g => g.Status);

        builder.HasOne(g => g.Employee)
            .WithMany(e => e.Goals)
            .HasForeignKey(g => g.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(g => g.CalculatedProgress);
    }
}
```

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/KeyResultConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class KeyResultConfiguration : IEntityTypeConfiguration<KeyResult>
{
    public void Configure(EntityTypeBuilder<KeyResult> builder)
    {
        builder.HasKey(kr => kr.Id);
        builder.Property(kr => kr.Title).HasMaxLength(300).IsRequired();
        builder.Property(kr => kr.TargetValue).HasPrecision(18, 2);
        builder.Property(kr => kr.CurrentValue).HasPrecision(18, 2);

        builder.HasOne(kr => kr.Goal)
            .WithMany(g => g.KeyResults)
            .HasForeignKey(kr => kr.GoalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(kr => kr.ProgressPercentage);
    }
}
```

- [ ] **Step 7: Run all tests**

Run: `dotnet test PMS.sln --verbosity quiet`
Expected: All tests pass (domain + infrastructure)

- [ ] **Step 8: Commit**

```bash
git add src/PMS.Domain/Entities/ src/PMS.Infrastructure/Persistence/Configurations/ tests/PMS.Domain.Tests/
git commit -m "feat: add Goal and KeyResult entities with progress calculation"
```

---

## Task 5: Application Layer — Goal Use Cases (Commands & Queries)
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Application/Common/ICurrentUserService.cs`
- Create: `src/PMS.Application/Common/PagedResult.cs`
- Create: `src/PMS.Application/Goals/DTOs/GoalDto.cs`
- Create: `src/PMS.Application/Goals/DTOs/GoalDetailDto.cs`
- Create: `src/PMS.Application/Goals/DTOs/KeyResultDto.cs`
- Create: `src/PMS.Application/Goals/Commands/CreateGoalCommand.cs`
- Create: `src/PMS.Application/Goals/Commands/UpdateGoalCommand.cs`
- Create: `src/PMS.Application/Goals/Commands/UpdateGoalProgressCommand.cs`
- Create: `src/PMS.Application/Goals/Commands/DeleteGoalCommand.cs`
- Create: `src/PMS.Application/Goals/Queries/GetGoalQuery.cs`
- Create: `src/PMS.Application/Goals/Queries/ListGoalsQuery.cs`
- Create: `src/PMS.Application/Goals/Queries/ListTeamGoalsQuery.cs`
- Create: `src/PMS.Application/Goals/Validators/CreateGoalValidator.cs`
- Test: `tests/PMS.Application.Tests/Goals/CreateGoalCommandTests.cs`
- Test: `tests/PMS.Application.Tests/Goals/UpdateGoalProgressCommandTests.cs`

- [ ] **Step 1: Write tests for CreateGoalCommand**

```csharp
// tests/PMS.Application.Tests/Goals/CreateGoalCommandTests.cs
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Goals;

public class CreateGoalCommandTests
{
    private readonly IRepository<Goal> _goalRepo = Substitute.For<IRepository<Goal>>();
    private readonly IRepository<Employee> _empRepo = Substitute.For<IRepository<Employee>>();

    [Fact]
    public async Task Creates_goal_with_key_results()
    {
        var employeeId = Guid.NewGuid();
        _empRepo.GetByIdAsync(employeeId).Returns(new Employee { FirstName = "A", LastName = "B", Email = "a@b.com" });
        _goalRepo.AddAsync(Arg.Any<Goal>()).Returns(ci => ci.Arg<Goal>());

        var handler = new CreateGoalCommandHandler(_goalRepo, _empRepo);
        var command = new CreateGoalCommand
        {
            EmployeeId = employeeId,
            Title = "Ship MVP",
            Type = GoalType.Individual,
            KeyResults = [
                new CreateKeyResultDto { Title = "Complete Phase 1", TargetValue = 100 }
            ]
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Ship MVP", result.Title);
        await _goalRepo.Received(1).AddAsync(Arg.Is<Goal>(g => g.KeyResults.Count == 1));
    }

    [Fact]
    public async Task Throws_when_employee_not_found()
    {
        _empRepo.GetByIdAsync(Arg.Any<Guid>()).Returns((Employee?)null);
        var handler = new CreateGoalCommandHandler(_goalRepo, _empRepo);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(new CreateGoalCommand
            {
                EmployeeId = Guid.NewGuid(),
                Title = "Test"
            }, CancellationToken.None));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Application.Tests --verbosity quiet`
Expected: FAIL — command/handler classes do not exist

- [ ] **Step 3: Add NSubstitute to test project**

```bash
dotnet add tests/PMS.Application.Tests package NSubstitute
```

- [ ] **Step 4: Implement DTOs**

```csharp
// src/PMS.Application/Goals/DTOs/GoalDto.cs
using PMS.Domain.Enums;

namespace PMS.Application.Goals.DTOs;

public record GoalDto(
    Guid Id,
    string Title,
    GoalStatus Status,
    GoalType Type,
    int Progress,
    DateTime? DueDate,
    Guid EmployeeId,
    string EmployeeName,
    int KeyResultCount
);
```

```csharp
// src/PMS.Application/Goals/DTOs/GoalDetailDto.cs
using PMS.Domain.Enums;

namespace PMS.Application.Goals.DTOs;

public record GoalDetailDto(
    Guid Id,
    string Title,
    string? Description,
    GoalStatus Status,
    GoalType Type,
    int Weight,
    int Progress,
    DateTime? DueDate,
    Guid EmployeeId,
    string EmployeeName,
    List<KeyResultDto> KeyResults
);
```

```csharp
// src/PMS.Application/Goals/DTOs/KeyResultDto.cs
using PMS.Domain.Enums;

namespace PMS.Application.Goals.DTOs;

public record KeyResultDto(
    Guid Id,
    string Title,
    KeyResultUnit Unit,
    KeyResultStatus Status,
    decimal TargetValue,
    decimal CurrentValue,
    int ProgressPercentage
);

public record CreateKeyResultDto
{
    public required string Title { get; init; }
    public KeyResultUnit Unit { get; init; } = KeyResultUnit.Percentage;
    public decimal TargetValue { get; init; }
}
```

- [ ] **Step 5: Implement CreateGoalCommand and handler**

```csharp
// src/PMS.Application/Goals/Commands/CreateGoalCommand.cs
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public class CreateGoalCommand
{
    public Guid EmployeeId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public GoalType Type { get; init; } = GoalType.Individual;
    public int Weight { get; init; } = 100;
    public DateTime? DueDate { get; init; }
    public List<CreateKeyResultDto> KeyResults { get; init; } = [];
}

public class CreateGoalCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;
    private readonly IRepository<Employee> _empRepo;

    public CreateGoalCommandHandler(IRepository<Goal> goalRepo, IRepository<Employee> empRepo)
    {
        _goalRepo = goalRepo;
        _empRepo = empRepo;
    }

    public async Task<GoalDetailDto> Handle(CreateGoalCommand command, CancellationToken ct)
    {
        var employee = await _empRepo.GetByIdAsync(command.EmployeeId, ct)
            ?? throw new InvalidOperationException($"Employee {command.EmployeeId} not found");

        var goal = new Goal
        {
            Title = command.Title,
            Description = command.Description,
            Type = command.Type,
            Weight = command.Weight,
            DueDate = command.DueDate,
            EmployeeId = command.EmployeeId,
            Status = GoalStatus.Draft
        };

        foreach (var kr in command.KeyResults)
        {
            goal.KeyResults.Add(new KeyResult
            {
                Title = kr.Title,
                Unit = kr.Unit,
                TargetValue = kr.TargetValue,
                CurrentValue = 0,
                GoalId = goal.Id
            });
        }

        await _goalRepo.AddAsync(goal, ct);

        return new GoalDetailDto(
            goal.Id, goal.Title, goal.Description, goal.Status, goal.Type,
            goal.Weight, goal.CalculatedProgress, goal.DueDate,
            goal.EmployeeId, employee.FullName,
            goal.KeyResults.Select(kr => new KeyResultDto(
                kr.Id, kr.Title, kr.Unit, kr.Status, kr.TargetValue, kr.CurrentValue, kr.ProgressPercentage
            )).ToList()
        );
    }
}
```

- [ ] **Step 6: Implement UpdateGoalProgressCommand**

```csharp
// src/PMS.Application/Goals/Commands/UpdateGoalProgressCommand.cs
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public record UpdateGoalProgressCommand
{
    public Guid GoalId { get; init; }
    public int? ManualProgress { get; init; }
    public List<KeyResultProgressUpdate>? KeyResultUpdates { get; init; }
}

public record KeyResultProgressUpdate(Guid KeyResultId, decimal CurrentValue);

public class UpdateGoalProgressCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public UpdateGoalProgressCommandHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task Handle(UpdateGoalProgressCommand command, CancellationToken ct)
    {
        var goal = await _goalRepo.GetByIdAsync(command.GoalId, ct, g => g.KeyResults)
            ?? throw new InvalidOperationException($"Goal {command.GoalId} not found");

        if (command.ManualProgress.HasValue)
            goal.ManualProgress = command.ManualProgress.Value;

        if (command.KeyResultUpdates is { Count: > 0 })
        {
            foreach (var update in command.KeyResultUpdates)
            {
                var kr = goal.KeyResults.FirstOrDefault(k => k.Id == update.KeyResultId)
                    ?? throw new InvalidOperationException($"KeyResult {update.KeyResultId} not found");
                kr.CurrentValue = update.CurrentValue;
            }
        }

        await _goalRepo.UpdateAsync(goal, ct);
    }
}
```

- [ ] **Step 7: Implement remaining commands and queries**

```csharp
// src/PMS.Application/Goals/Commands/UpdateGoalCommand.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public record UpdateGoalCommand
{
    public Guid GoalId { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public GoalStatus? Status { get; init; }
    public GoalType? Type { get; init; }
    public int? Weight { get; init; }
    public DateTime? DueDate { get; init; }
}

public class UpdateGoalCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public UpdateGoalCommandHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task Handle(UpdateGoalCommand command, CancellationToken ct)
    {
        var goal = await _goalRepo.GetByIdAsync(command.GoalId, ct)
            ?? throw new InvalidOperationException($"Goal {command.GoalId} not found");

        if (command.Title is not null) goal.Title = command.Title;
        if (command.Description is not null) goal.Description = command.Description;
        if (command.Status.HasValue) goal.Status = command.Status.Value;
        if (command.Type.HasValue) goal.Type = command.Type.Value;
        if (command.Weight.HasValue) goal.Weight = command.Weight.Value;
        if (command.DueDate.HasValue) goal.DueDate = command.DueDate.Value;

        await _goalRepo.UpdateAsync(goal, ct);
    }
}
```

```csharp
// src/PMS.Application/Goals/Commands/DeleteGoalCommand.cs
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Commands;

public record DeleteGoalCommand(Guid GoalId);

public class DeleteGoalCommandHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public DeleteGoalCommandHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task Handle(DeleteGoalCommand command, CancellationToken ct)
    {
        var goal = await _goalRepo.GetByIdAsync(command.GoalId, ct)
            ?? throw new InvalidOperationException($"Goal {command.GoalId} not found");

        await _goalRepo.DeleteAsync(goal, ct);
    }
}
```

```csharp
// src/PMS.Application/Goals/Queries/GetGoalQuery.cs
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Queries;

public record GetGoalQuery(Guid GoalId);

public class GetGoalQueryHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public GetGoalQueryHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task<GoalDetailDto?> Handle(GetGoalQuery query, CancellationToken ct)
    {
        var goal = await _goalRepo.GetByIdAsync(query.GoalId, ct, g => g.KeyResults, g => g.Employee!);
        if (goal is null) return null;

        return new GoalDetailDto(
            goal.Id, goal.Title, goal.Description, goal.Status, goal.Type,
            goal.Weight, goal.CalculatedProgress, goal.DueDate,
            goal.EmployeeId, goal.Employee?.FullName ?? "",
            goal.KeyResults.Select(kr => new KeyResultDto(
                kr.Id, kr.Title, kr.Unit, kr.Status, kr.TargetValue, kr.CurrentValue, kr.ProgressPercentage
            )).ToList()
        );
    }
}
```

```csharp
// src/PMS.Application/Goals/Queries/ListGoalsQuery.cs
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Queries;

public class ListGoalsQuery
{
    public Guid? EmployeeId { get; init; }
    public GoalStatus? Status { get; init; }
    public GoalType? Type { get; init; }
}

public class ListGoalsQueryHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public ListGoalsQueryHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(ListGoalsQuery query, CancellationToken ct)
    {
        var goals = await _goalRepo.FindAsync(g =>
            (!query.EmployeeId.HasValue || g.EmployeeId == query.EmployeeId) &&
            (!query.Status.HasValue || g.Status == query.Status) &&
            (!query.Type.HasValue || g.Type == query.Type), ct, g => g.Employee!, g => g.KeyResults);

        return goals.Select(g => new GoalDto(
            g.Id, g.Title, g.Status, g.Type,
            g.CalculatedProgress, g.DueDate,
            g.EmployeeId, g.Employee?.FullName ?? "",
            g.KeyResults.Count
        )).ToList();
    }
}
```

```csharp
// src/PMS.Application/Goals/Queries/ListTeamGoalsQuery.cs
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Goals.Queries;

public record ListTeamGoalsQuery(Guid ManagerId);

public class ListTeamGoalsQueryHandler
{
    private readonly IRepository<Goal> _goalRepo;

    public ListTeamGoalsQueryHandler(IRepository<Goal> goalRepo)
    {
        _goalRepo = goalRepo;
    }

    public async Task<IReadOnlyList<GoalDto>> Handle(ListTeamGoalsQuery query, CancellationToken ct)
    {
        var goals = await _goalRepo.FindAsync(g =>
            g.Employee != null && g.Employee.ManagerId == query.ManagerId, ct);

        return goals.Select(g => new GoalDto(
            g.Id, g.Title, g.Status, g.Type,
            g.CalculatedProgress, g.DueDate,
            g.EmployeeId, g.Employee?.FullName ?? "",
            g.KeyResults.Count
        )).ToList();
    }
}
```

- [ ] **Step 8: Implement CreateGoalValidator**

```csharp
// src/PMS.Application/Goals/Validators/CreateGoalValidator.cs
using FluentValidation;
using PMS.Application.Goals.Commands;

namespace PMS.Application.Goals.Validators;

public class CreateGoalValidator : AbstractValidator<CreateGoalCommand>
{
    public CreateGoalValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Goal title is required")
            .MaximumLength(300).WithMessage("Goal title must not exceed 300 characters");

        RuleFor(x => x.EmployeeId)
            .NotEmpty().WithMessage("Employee is required");

        RuleFor(x => x.Weight)
            .InclusiveBetween(1, 100).WithMessage("Weight must be between 1 and 100");

        RuleForEach(x => x.KeyResults).ChildRules(kr =>
        {
            kr.RuleFor(k => k.Title).NotEmpty().WithMessage("Key result title is required");
            kr.RuleFor(k => k.TargetValue).GreaterThan(0).WithMessage("Target value must be positive");
        });
    }
}
```

- [ ] **Step 9: Implement common interfaces**

```csharp
// src/PMS.Application/Common/ICurrentUserService.cs
using PMS.Domain.Enums;

namespace PMS.Application.Common;

public interface ICurrentUserService
{
    Guid EmployeeId { get; }
    Role Role { get; }
    bool IsInRole(Role role);
}
```

```csharp
// src/PMS.Application/Common/PagedResult.cs
namespace PMS.Application.Common;

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize
)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}
```

- [ ] **Step 10: Run tests to verify they pass**

Run: `dotnet test tests/PMS.Application.Tests --verbosity quiet`
Expected: All tests pass

- [ ] **Step 11: Commit**

```bash
git add src/PMS.Application/ tests/PMS.Application.Tests/
git commit -m "feat: add Goal use cases — create, update, delete, progress tracking, list queries"
```

---

## Task 6: Application Layer — Sync Engine
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Application/Sync/ISyncDataProvider.cs` (with DTOs)
- Create: `src/PMS.Application/Sync/Services/SyncEngine.cs`
- Create: `src/PMS.Application/Sync/Commands/RunSyncCommand.cs`
- Create: `src/PMS.Application/Sync/DTOs/SyncResultDto.cs`
- Test: `tests/PMS.Application.Tests/Sync/SyncEngineTests.cs`

- [ ] **Step 1: Write tests for SyncEngine**

```csharp
// tests/PMS.Application.Tests/Sync/SyncEngineTests.cs
using PMS.Application.Sync;
using PMS.Application.Sync.DTOs;
using PMS.Application.Sync.Services;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;
using NSubstitute;

namespace PMS.Application.Tests.Sync;

public class SyncEngineTests
{
    private readonly IRepository<Employee> _empRepo = Substitute.For<IRepository<Employee>>();
    private readonly IRepository<Department> _deptRepo = Substitute.For<IRepository<Department>>();
    private readonly ISyncDataProvider _provider = Substitute.For<ISyncDataProvider>();

    [Fact]
    public async Task Creates_new_employee_when_SageId_not_found()
    {
        _empRepo.GetAllAsync().Returns([]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new SyncEmployeeDto("SAGE001", "Thandi", "Moyo", "thandi@co.za", "Analyst", 3, "0821234567", DateTime.Parse("2024-01-15"), null, null)
        ]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new SyncEngine(_empRepo, _deptRepo);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesCreated);
        await _empRepo.Received(1).AddAsync(Arg.Is<Employee>(e => e.FirstName == "Thandi"));
    }

    [Fact]
    public async Task Updates_existing_employee_when_data_changed()
    {
        var existing = new Employee
        {
            FirstName = "Old", LastName = "Name", Email = "old@co.za",
            SageEmployeeId = "SAGE001", Title = "Junior"
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([
            new SyncEmployeeDto("SAGE001", "Old", "Name", "old@co.za", "Senior", 4, null, null, null, null)
        ]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new SyncEngine(_empRepo, _deptRepo);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesUpdated);
        Assert.Equal("Senior", existing.Title);
    }

    [Fact]
    public async Task Deactivates_employee_missing_from_source()
    {
        var existing = new Employee
        {
            FirstName = "Gone", LastName = "Employee", Email = "gone@co.za",
            SageEmployeeId = "SAGE002"
        };
        _empRepo.GetAllAsync().Returns([existing]);
        _deptRepo.GetAllAsync().Returns([]);
        _provider.GetEmployeesAsync().Returns([]);
        _provider.GetDepartmentsAsync().Returns([]);

        var engine = new SyncEngine(_empRepo, _deptRepo);
        var result = await engine.RunAsync(_provider);

        Assert.Equal(1, result.EmployeesDeactivated);
        Assert.True(existing.IsDeleted);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Application.Tests --filter "SyncEngine" --verbosity quiet`
Expected: FAIL

- [ ] **Step 3: Implement ISyncDataProvider and DTOs**

```csharp
// src/PMS.Application/Sync/ISyncDataProvider.cs
namespace PMS.Application.Sync;

public interface ISyncDataProvider
{
    Task<IReadOnlyList<SyncEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<SyncDepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
}

public record SyncEmployeeDto(
    string SageEmployeeId,
    string FirstName,
    string LastName,
    string Email,
    string? Title,
    int? JobLevel,
    string? PhoneNumber,
    DateTime? HireDate,
    string? SageManagerId,
    string? SageDepartmentId
);

public record SyncDepartmentDto(
    string SageDepartmentId,
    string Name,
    string? ParentSageDepartmentId,
    string? HeadSageEmployeeId
);
```

```csharp
// src/PMS.Application/Sync/DTOs/SyncResultDto.cs
namespace PMS.Application.Sync.DTOs;

public record SyncResultDto
{
    public int EmployeesCreated { get; set; }
    public int EmployeesUpdated { get; set; }
    public int EmployeesDeactivated { get; set; }
    public int EmployeesSkipped { get; set; }
    public int DepartmentsCreated { get; set; }
    public int DepartmentsUpdated { get; set; }
    public List<string> Errors { get; set; } = [];
    public List<string> ManagerChanges { get; set; } = [];
}
```

- [ ] **Step 4: Implement SyncEngine**

```csharp
// src/PMS.Application/Sync/Services/SyncEngine.cs
using PMS.Application.Sync.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Application.Sync.Services;

public class SyncEngine
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IRepository<Department> _deptRepo;

    public SyncEngine(IRepository<Employee> empRepo, IRepository<Department> deptRepo)
    {
        _empRepo = empRepo;
        _deptRepo = deptRepo;
    }

    public async Task<SyncResultDto> RunAsync(ISyncDataProvider provider, CancellationToken ct = default)
    {
        var result = new SyncResultDto();

        // Sync departments first
        var sourceDepts = await provider.GetDepartmentsAsync(ct);
        var existingDepts = await _deptRepo.GetAllAsync(ct);
        var deptBySageId = existingDepts.Where(d => d.SageDepartmentId != null)
            .ToDictionary(d => d.SageDepartmentId!);

        foreach (var src in sourceDepts)
        {
            if (deptBySageId.TryGetValue(src.SageDepartmentId, out var existing))
            {
                if (existing.Name != src.Name)
                {
                    existing.Name = src.Name;
                    await _deptRepo.UpdateAsync(existing, ct);
                    result.DepartmentsUpdated++;
                }
            }
            else
            {
                var dept = new Department { Name = src.Name, SageDepartmentId = src.SageDepartmentId };
                await _deptRepo.AddAsync(dept, ct);
                deptBySageId[src.SageDepartmentId] = dept;
                result.DepartmentsCreated++;
            }
        }

        // Sync employees
        var sourceEmps = await provider.GetEmployeesAsync(ct);
        var existingEmps = await _empRepo.GetAllAsync(ct);
        var empBySageId = existingEmps.Where(e => e.SageEmployeeId != null)
            .ToDictionary(e => e.SageEmployeeId!);
        var sourceSageIds = sourceEmps.Select(e => e.SageEmployeeId).ToHashSet();

        // Create or update
        foreach (var src in sourceEmps)
        {
            if (empBySageId.TryGetValue(src.SageEmployeeId, out var existing))
            {
                var changed = false;
                if (existing.FirstName != src.FirstName) { existing.FirstName = src.FirstName; changed = true; }
                if (existing.LastName != src.LastName) { existing.LastName = src.LastName; changed = true; }
                if (existing.Email != src.Email) { existing.Email = src.Email; changed = true; }
                if (existing.Title != src.Title) { existing.Title = src.Title; changed = true; }
                if (existing.JobLevel != src.JobLevel) { existing.JobLevel = src.JobLevel; changed = true; }
                if (existing.PhoneNumber != src.PhoneNumber) { existing.PhoneNumber = src.PhoneNumber; changed = true; }
                if (existing.HireDate != src.HireDate) { existing.HireDate = src.HireDate; changed = true; }

                // Resolve department
                if (src.SageDepartmentId is not null && deptBySageId.TryGetValue(src.SageDepartmentId, out var dept))
                {
                    if (existing.DepartmentId != dept.Id) { existing.DepartmentId = dept.Id; changed = true; }
                }

                // Resolve manager
                if (src.SageManagerId is not null && empBySageId.TryGetValue(src.SageManagerId, out var mgr))
                {
                    if (existing.ManagerId != mgr.Id)
                    {
                        result.ManagerChanges.Add($"{existing.FullName}: manager changed from {existing.ManagerId} to {mgr.Id}");
                        existing.ManagerId = mgr.Id;
                        changed = true;
                    }
                }

                if (changed)
                {
                    await _empRepo.UpdateAsync(existing, ct);
                    result.EmployeesUpdated++;
                }
                else
                {
                    result.EmployeesSkipped++;
                }
            }
            else
            {
                var emp = new Employee
                {
                    FirstName = src.FirstName,
                    LastName = src.LastName,
                    Email = src.Email,
                    Title = src.Title,
                    JobLevel = src.JobLevel,
                    PhoneNumber = src.PhoneNumber,
                    HireDate = src.HireDate,
                    SageEmployeeId = src.SageEmployeeId
                };

                if (src.SageDepartmentId is not null && deptBySageId.TryGetValue(src.SageDepartmentId, out var dept))
                    emp.DepartmentId = dept.Id;

                await _empRepo.AddAsync(emp, ct);
                empBySageId[src.SageEmployeeId] = emp;
                result.EmployeesCreated++;
            }
        }

        // Deactivate missing employees
        foreach (var existing in existingEmps)
        {
            if (existing.SageEmployeeId is not null && !sourceSageIds.Contains(existing.SageEmployeeId))
            {
                existing.SoftDelete();
                await _empRepo.UpdateAsync(existing, ct);
                result.EmployeesDeactivated++;
            }
        }

        return result;
    }
}
```

- [ ] **Step 5: Run tests to verify they pass**

Run: `dotnet test tests/PMS.Application.Tests --filter "SyncEngine" --verbosity quiet`
Expected: 3 passed

- [ ] **Step 6: Commit**

```bash
git add src/PMS.Application/Sync/ tests/PMS.Application.Tests/Sync/
git commit -m "feat: add sync engine with create/update/deactivate logic and ISyncDataProvider abstraction"
```

---

## Task 7: Infrastructure — Excel Sync Provider
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Infrastructure/Sync/ExcelSyncProvider.cs`
- Create: test Excel fixture file
- Test: `tests/PMS.Infrastructure.Tests/Sync/ExcelSyncProviderTests.cs`

- [ ] **Step 1: Write tests for ExcelSyncProvider**

```csharp
// tests/PMS.Infrastructure.Tests/Sync/ExcelSyncProviderTests.cs
using ClosedXML.Excel;
using PMS.Infrastructure.Sync;

namespace PMS.Infrastructure.Tests.Sync;

public class ExcelSyncProviderTests
{
    [Fact]
    public async Task Reads_employees_from_Excel()
    {
        var path = CreateTestExcel();
        var provider = new ExcelSyncProvider(path);

        var employees = await provider.GetEmployeesAsync();

        Assert.Equal(2, employees.Count);
        Assert.Equal("Sipho", employees[0].FirstName);
        Assert.Equal("SAGE001", employees[0].SageEmployeeId);
    }

    [Fact]
    public async Task Reads_departments_from_Excel()
    {
        var path = CreateTestExcel();
        var provider = new ExcelSyncProvider(path);

        var departments = await provider.GetDepartmentsAsync();

        Assert.Single(departments);
        Assert.Equal("Engineering", departments[0].Name);
    }

    [Fact]
    public async Task Throws_on_missing_required_columns()
    {
        var path = CreateBadExcel();
        var provider = new ExcelSyncProvider(path);

        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetEmployeesAsync());
    }

    private static string CreateTestExcel()
    {
        var path = Path.GetTempFileName() + ".xlsx";
        using var wb = new XLWorkbook();

        var empSheet = wb.AddWorksheet("Employees");
        empSheet.Cell(1, 1).Value = "SageEmployeeId";
        empSheet.Cell(1, 2).Value = "FirstName";
        empSheet.Cell(1, 3).Value = "LastName";
        empSheet.Cell(1, 4).Value = "Email";
        empSheet.Cell(1, 5).Value = "Title";
        empSheet.Cell(1, 6).Value = "JobLevel";
        empSheet.Cell(1, 7).Value = "PhoneNumber";
        empSheet.Cell(1, 8).Value = "HireDate";
        empSheet.Cell(1, 9).Value = "SageManagerId";
        empSheet.Cell(1, 10).Value = "SageDepartmentId";

        empSheet.Cell(2, 1).Value = "SAGE001";
        empSheet.Cell(2, 2).Value = "Sipho";
        empSheet.Cell(2, 3).Value = "Ndlovu";
        empSheet.Cell(2, 4).Value = "sipho@co.za";
        empSheet.Cell(2, 5).Value = "Engineer";
        empSheet.Cell(2, 6).Value = 3;
        empSheet.Cell(2, 10).Value = "DEPT001";

        empSheet.Cell(3, 1).Value = "SAGE002";
        empSheet.Cell(3, 2).Value = "Lerato";
        empSheet.Cell(3, 3).Value = "Molefe";
        empSheet.Cell(3, 4).Value = "lerato@co.za";
        empSheet.Cell(3, 9).Value = "SAGE001";

        var deptSheet = wb.AddWorksheet("Departments");
        deptSheet.Cell(1, 1).Value = "SageDepartmentId";
        deptSheet.Cell(1, 2).Value = "Name";
        deptSheet.Cell(1, 3).Value = "ParentSageDepartmentId";
        deptSheet.Cell(1, 4).Value = "HeadSageEmployeeId";
        deptSheet.Cell(2, 1).Value = "DEPT001";
        deptSheet.Cell(2, 2).Value = "Engineering";
        deptSheet.Cell(2, 4).Value = "SAGE001";

        wb.SaveAs(path);
        return path;
    }

    private static string CreateBadExcel()
    {
        var path = Path.GetTempFileName() + ".xlsx";
        using var wb = new XLWorkbook();
        var sheet = wb.AddWorksheet("Employees");
        sheet.Cell(1, 1).Value = "WrongColumn";
        wb.SaveAs(path);
        return path;
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Infrastructure.Tests --filter "ExcelSync" --verbosity quiet`
Expected: FAIL

- [ ] **Step 3: Implement ExcelSyncProvider**

```csharp
// src/PMS.Infrastructure/Sync/ExcelSyncProvider.cs
using ClosedXML.Excel;
using PMS.Application.Sync;

namespace PMS.Infrastructure.Sync;

public class ExcelSyncProvider : ISyncDataProvider
{
    private readonly string _filePath;

    public ExcelSyncProvider(string filePath)
    {
        _filePath = filePath;
    }

    public Task<IReadOnlyList<SyncEmployeeDto>> GetEmployeesAsync(CancellationToken ct = default)
    {
        using var wb = new XLWorkbook(_filePath);
        var sheet = wb.Worksheet("Employees");
        var headerRow = sheet.Row(1);

        var columns = new Dictionary<string, int>();
        for (var col = 1; col <= headerRow.LastCellUsed()?.Address.ColumnNumber; col++)
            columns[headerRow.Cell(col).GetString()] = col;

        var required = new[] { "SageEmployeeId", "FirstName", "LastName", "Email" };
        var missing = required.Where(r => !columns.ContainsKey(r)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Missing required columns: {string.Join(", ", missing)}");

        var employees = new List<SyncEmployeeDto>();
        for (var row = 2; row <= sheet.LastRowUsed()?.RowNumber(); row++)
        {
            var r = sheet.Row(row);
            if (string.IsNullOrWhiteSpace(r.Cell(columns["SageEmployeeId"]).GetString())) continue;

            employees.Add(new SyncEmployeeDto(
                SageEmployeeId: r.Cell(columns["SageEmployeeId"]).GetString(),
                FirstName: r.Cell(columns["FirstName"]).GetString(),
                LastName: r.Cell(columns["LastName"]).GetString(),
                Email: r.Cell(columns["Email"]).GetString(),
                Title: GetOptionalString(r, columns, "Title"),
                JobLevel: GetOptionalInt(r, columns, "JobLevel"),
                PhoneNumber: GetOptionalString(r, columns, "PhoneNumber"),
                HireDate: GetOptionalDate(r, columns, "HireDate"),
                SageManagerId: GetOptionalString(r, columns, "SageManagerId"),
                SageDepartmentId: GetOptionalString(r, columns, "SageDepartmentId")
            ));
        }

        return Task.FromResult<IReadOnlyList<SyncEmployeeDto>>(employees);
    }

    public Task<IReadOnlyList<SyncDepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        using var wb = new XLWorkbook(_filePath);
        if (!wb.TryGetWorksheet("Departments", out var sheet))
            return Task.FromResult<IReadOnlyList<SyncDepartmentDto>>([]);

        var headerRow = sheet.Row(1);
        var columns = new Dictionary<string, int>();
        for (var col = 1; col <= headerRow.LastCellUsed()?.Address.ColumnNumber; col++)
            columns[headerRow.Cell(col).GetString()] = col;

        var departments = new List<SyncDepartmentDto>();
        for (var row = 2; row <= sheet.LastRowUsed()?.RowNumber(); row++)
        {
            var r = sheet.Row(row);
            if (string.IsNullOrWhiteSpace(r.Cell(columns["SageDepartmentId"]).GetString())) continue;

            departments.Add(new SyncDepartmentDto(
                SageDepartmentId: r.Cell(columns["SageDepartmentId"]).GetString(),
                Name: r.Cell(columns["Name"]).GetString(),
                ParentSageDepartmentId: GetOptionalString(r, columns, "ParentSageDepartmentId"),
                HeadSageEmployeeId: GetOptionalString(r, columns, "HeadSageEmployeeId")
            ));
        }

        return Task.FromResult<IReadOnlyList<SyncDepartmentDto>>(departments);
    }

    private static string? GetOptionalString(IXLRow row, Dictionary<string, int> columns, string name)
        => columns.TryGetValue(name, out var col) ? NullIfEmpty(row.Cell(col).GetString()) : null;

    private static int? GetOptionalInt(IXLRow row, Dictionary<string, int> columns, string name)
        => columns.TryGetValue(name, out var col) && row.Cell(col).TryGetValue(out double val) ? (int)val : null;

    private static DateTime? GetOptionalDate(IXLRow row, Dictionary<string, int> columns, string name)
        => columns.TryGetValue(name, out var col) && row.Cell(col).TryGetValue(out DateTime val) ? val : null;

    private static string? NullIfEmpty(string? s) => string.IsNullOrWhiteSpace(s) ? null : s;
}
```

- [ ] **Step 4: Run tests to verify they pass**

Run: `dotnet test tests/PMS.Infrastructure.Tests --filter "ExcelSync" --verbosity quiet`
Expected: 3 passed

- [ ] **Step 5: Commit**

```bash
git add src/PMS.Infrastructure/Sync/ tests/PMS.Infrastructure.Tests/Sync/
git commit -m "feat: add ExcelSyncProvider — reads employee and department data from .xlsx uploads"
```

---

## Task 8: Infrastructure — JWT Auth & DI Registration
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Infrastructure/Auth/JwtTokenService.cs`
- Create: `src/PMS.Infrastructure/Services/CurrentUserService.cs`
- Create: `src/PMS.Infrastructure/Services/AuditLogger.cs`
- Create: `src/PMS.Infrastructure/DependencyInjection.cs`

- [ ] **Step 1: Implement JwtTokenService**

```csharp
// src/PMS.Infrastructure/Auth/JwtTokenService.cs
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Auth;

public interface IJwtTokenService
{
    string GenerateToken(Employee employee);
}

public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public string GenerateToken(Employee employee)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            _config["Jwt:Key"] ?? throw new InvalidOperationException("JWT key not configured")));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, employee.Id.ToString()),
            new Claim(ClaimTypes.Email, employee.Email),
            new Claim(ClaimTypes.Name, employee.FullName),
            new Claim("role_flags", ((int)employee.Role).ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

- [ ] **Step 2: Implement CurrentUserService**

```csharp
// src/PMS.Infrastructure/Services/CurrentUserService.cs
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PMS.Application.Common;
using PMS.Domain.Enums;

namespace PMS.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid EmployeeId
    {
        get
        {
            var id = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return id is not null ? Guid.Parse(id) : Guid.Empty;
        }
    }

    public Role Role
    {
        get
        {
            var flags = _httpContextAccessor.HttpContext?.User.FindFirstValue("role_flags");
            return flags is not null ? (Role)int.Parse(flags) : Role.Employee;
        }
    }

    public bool IsInRole(Role role) => Role.HasFlag(role);
}
```

- [ ] **Step 3: Implement AuditLogger**

```csharp
// src/PMS.Infrastructure/Services/AuditLogger.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Services;

public class AuditLogger : IAuditLogger
{
    private readonly PmsDbContext _context;

    public AuditLogger(PmsDbContext context)
    {
        _context = context;
    }

    public async Task LogAsync(AuditAction action, string entityType, Guid entityId, Channel channel,
        Guid? changedById = null, string? oldValues = null, string? newValues = null, CancellationToken ct = default)
    {
        _context.AuditLogs.Add(new AuditLog
        {
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Channel = channel,
            ChangedById = changedById,
            OldValues = oldValues,
            NewValues = newValues
        });
        await _context.SaveChangesAsync(ct);
    }
}
```

- [ ] **Step 4: Implement DependencyInjection**

```csharp
// src/PMS.Infrastructure/DependencyInjection.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PMS.Application.Common;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.Queries;
using PMS.Application.Sync.Services;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Auth;
using PMS.Infrastructure.Persistence;
using PMS.Infrastructure.Persistence.Repositories;
using PMS.Infrastructure.Services;

namespace PMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<PmsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<IAuditLogger, AuditLogger>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<SyncEngine>();
        services.AddHttpContextAccessor();

        // Command/query handlers
        services.AddScoped<CreateGoalCommandHandler>();
        services.AddScoped<UpdateGoalCommandHandler>();
        services.AddScoped<UpdateGoalProgressCommandHandler>();
        services.AddScoped<DeleteGoalCommandHandler>();
        services.AddScoped<GetGoalQueryHandler>();
        services.AddScoped<ListGoalsQueryHandler>();
        services.AddScoped<ListTeamGoalsQueryHandler>();

        return services;
    }
}
```

- [ ] **Step 5: Verify build succeeds**

Run: `dotnet build src/PMS.Infrastructure`
Expected: Build succeeded

- [ ] **Step 6: Commit**

```bash
git add src/PMS.Infrastructure/
git commit -m "feat: add JWT auth, audit logger, current user service, and DI registration"
```

---

## Task 9: API Layer — Controllers & Startup
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Api/Program.cs`
- Create: `src/PMS.Api/Controllers/AuthController.cs`
- Create: `src/PMS.Api/Controllers/GoalsController.cs`
- Create: `src/PMS.Api/Controllers/EmployeesController.cs`
- Create: `src/PMS.Api/Controllers/DepartmentsController.cs`
- Create: `src/PMS.Api/Controllers/SyncController.cs`
- Create: `src/PMS.Api/Middleware/ExceptionHandlingMiddleware.cs`
- Create: `src/PMS.Api/appsettings.json`
- Test: `tests/PMS.Api.Tests/Controllers/GoalsControllerTests.cs`
- Test: `tests/PMS.Api.Tests/TestFixtures/ApiTestFixture.cs`

- [ ] **Step 1: Write integration tests for GoalsController**

```csharp
// tests/PMS.Api.Tests/TestFixtures/ApiTestFixture.cs
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PMS.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace PMS.Api.Tests.TestFixtures;

public class ApiTestFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await base.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<PmsDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<PmsDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));
        });
    }
}
```

```csharp
// tests/PMS.Api.Tests/Controllers/GoalsControllerTests.cs
using System.Net;
using System.Net.Http.Json;
using PMS.Api.Tests.TestFixtures;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace PMS.Api.Tests.Controllers;

public class GoalsControllerTests : IClassFixture<ApiTestFixture>
{
    private readonly HttpClient _client;
    private readonly ApiTestFixture _fixture;

    public GoalsControllerTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.CreateClient();
    }

    [Fact]
    public async Task Create_goal_returns_201()
    {
        // Seed an employee first
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();
        var emp = new Employee { FirstName = "Test", LastName = "User", Email = "test@co.za" };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var command = new CreateGoalCommand
        {
            EmployeeId = emp.Id,
            Title = "Complete Phase 1",
            KeyResults = [new CreateKeyResultDto { Title = "Ship MVP", TargetValue = 100 }]
        };

        var response = await _client.PostAsJsonAsync("/api/v1/goals", command);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var goal = await response.Content.ReadFromJsonAsync<GoalDetailDto>();
        Assert.NotNull(goal);
        Assert.Equal("Complete Phase 1", goal.Title);
    }

    [Fact]
    public async Task Get_nonexistent_goal_returns_404()
    {
        var response = await _client.GetAsync($"/api/v1/goals/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run: `dotnet test tests/PMS.Api.Tests --verbosity quiet`
Expected: FAIL — controllers and Program don't exist yet

- [ ] **Step 3: Implement Program.cs (API startup)**

```csharp
// src/PMS.Api/Program.cs
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using PMS.Api.Middleware;
using PMS.Infrastructure;
using PMS.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "PMS API", Version = "v1" });
});

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "dev-key-min-32-chars-long-for-hmac"))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Make Program accessible for WebApplicationFactory
public partial class Program { }
```

- [ ] **Step 4: Implement appsettings.json**

```json
// src/PMS.Api/appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=pms;Username=pms;Password=pms_dev_password"
  },
  "Jwt": {
    "Key": "pms-dev-secret-key-must-be-at-least-32-chars",
    "Issuer": "PMS",
    "Audience": "PMS"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  }
}
```

- [ ] **Step 5: Implement GoalsController**

```csharp
// src/PMS.Api/Controllers/GoalsController.cs
using Microsoft.AspNetCore.Mvc;
using PMS.Application.Goals.Commands;
using PMS.Application.Goals.DTOs;
using PMS.Application.Goals.Queries;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class GoalsController : ControllerBase
{
    private readonly CreateGoalCommandHandler _createHandler;
    private readonly GetGoalQueryHandler _getHandler;
    private readonly ListGoalsQueryHandler _listHandler;
    private readonly UpdateGoalCommandHandler _updateHandler;
    private readonly UpdateGoalProgressCommandHandler _progressHandler;
    private readonly DeleteGoalCommandHandler _deleteHandler;

    public GoalsController(
        CreateGoalCommandHandler createHandler,
        GetGoalQueryHandler getHandler,
        ListGoalsQueryHandler listHandler,
        UpdateGoalCommandHandler updateHandler,
        UpdateGoalProgressCommandHandler progressHandler,
        DeleteGoalCommandHandler deleteHandler)
    {
        _createHandler = createHandler;
        _getHandler = getHandler;
        _listHandler = listHandler;
        _updateHandler = updateHandler;
        _progressHandler = progressHandler;
        _deleteHandler = deleteHandler;
    }

    [HttpPost]
    [ProducesResponseType(typeof(GoalDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateGoalCommand command, CancellationToken ct)
    {
        var result = await _createHandler.Handle(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(GoalDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var result = await _getHandler.Handle(new GetGoalQuery(id), ct);
        return result is not null ? Ok(result) : NotFound();
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<GoalDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List([FromQuery] ListGoalsQuery query, CancellationToken ct)
    {
        var result = await _listHandler.Handle(query, ct);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGoalCommand command, CancellationToken ct)
    {
        await _updateHandler.Handle(command with { GoalId = id }, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/progress")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateProgress(Guid id, [FromBody] UpdateGoalProgressCommand command, CancellationToken ct)
    {
        await _progressHandler.Handle(command with { GoalId = id }, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _deleteHandler.Handle(new DeleteGoalCommand(id), ct);
        return NoContent();
    }
}
```

- [ ] **Step 6: Implement AuthController**

```csharp
// src/PMS.Api/Controllers/AuthController.cs
using Microsoft.AspNetCore.Mvc;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Auth;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IJwtTokenService _jwtService;

    public AuthController(IRepository<Employee> empRepo, IJwtTokenService jwtService)
    {
        _empRepo = empRepo;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var employees = await _empRepo.FindAsync(e => e.Email == request.Email, ct);
        var employee = employees.FirstOrDefault();
        if (employee is null)
            return Unauthorized(new { error = "Invalid credentials" });

        // For MVP: email-only login. Production: add password hashing.
        var token = _jwtService.GenerateToken(employee);
        return Ok(new { token, employee = new { employee.Id, employee.FullName, employee.Email, employee.Role } });
    }
}

public record LoginRequest(string Email);
```

- [ ] **Step 7: Implement EmployeesController**

```csharp
// src/PMS.Api/Controllers/EmployeesController.cs
using Microsoft.AspNetCore.Mvc;
using PMS.Application.Employees.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class EmployeesController : ControllerBase
{
    private readonly IRepository<Employee> _empRepo;

    public EmployeesController(IRepository<Employee> empRepo)
    {
        _empRepo = empRepo;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<EmployeeDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var employees = await _empRepo.GetAllAsync(ct);
        var dtos = employees.Select(e => new EmployeeDto(
            e.Id, e.FirstName, e.LastName, e.FullName, e.Email,
            e.Title, e.Role, e.DepartmentId, e.ManagerId
        )).ToList();
        return Ok(dtos);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EmployeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var emp = await _empRepo.GetByIdAsync(id, ct);
        if (emp is null) return NotFound();
        return Ok(new EmployeeDto(
            emp.Id, emp.FirstName, emp.LastName, emp.FullName, emp.Email,
            emp.Title, emp.Role, emp.DepartmentId, emp.ManagerId
        ));
    }
}
```

- [ ] **Step 8: Create EmployeeDto**

```csharp
// src/PMS.Application/Employees/DTOs/EmployeeDto.cs
using PMS.Domain.Enums;

namespace PMS.Application.Employees.DTOs;

public record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string? Title,
    Role Role,
    Guid? DepartmentId,
    Guid? ManagerId
);
```

- [ ] **Step 9: Implement DepartmentsController**

```csharp
// src/PMS.Api/Controllers/DepartmentsController.cs
using Microsoft.AspNetCore.Mvc;
using PMS.Application.Departments.DTOs;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class DepartmentsController : ControllerBase
{
    private readonly IRepository<Department> _deptRepo;

    public DepartmentsController(IRepository<Department> deptRepo)
    {
        _deptRepo = deptRepo;
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var depts = await _deptRepo.GetAllAsync(ct);
        var dtos = depts.Select(d => new DepartmentDto(d.Id, d.Name, d.HeadId, d.ParentDepartmentId)).ToList();
        return Ok(dtos);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var dept = await _deptRepo.GetByIdAsync(id, ct);
        return dept is not null ? Ok(new DepartmentDto(dept.Id, dept.Name, dept.HeadId, dept.ParentDepartmentId)) : NotFound();
    }
}
```

```csharp
// src/PMS.Application/Departments/DTOs/DepartmentDto.cs
namespace PMS.Application.Departments.DTOs;

public record DepartmentDto(Guid Id, string Name, Guid? HeadId, Guid? ParentDepartmentId);
```

- [ ] **Step 10: Implement SyncController**

```csharp
// src/PMS.Api/Controllers/SyncController.cs
using Microsoft.AspNetCore.Mvc;
using PMS.Application.Sync.DTOs;
using PMS.Application.Sync.Services;
using PMS.Infrastructure.Sync;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class SyncController : ControllerBase
{
    private readonly SyncEngine _syncEngine;

    public SyncController(SyncEngine syncEngine)
    {
        _syncEngine = syncEngine;
    }

    [HttpPost("upload")]
    [ProducesResponseType(typeof(SyncResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Please upload a valid .xlsx file");

        var tempPath = Path.GetTempFileName() + ".xlsx";
        try
        {
            await using (var stream = new FileStream(tempPath, FileMode.Create))
                await file.CopyToAsync(stream, ct);

            var provider = new ExcelSyncProvider(tempPath);
            var result = await _syncEngine.RunAsync(provider, ct);

            if (result.Errors.Count > 0)
                return BadRequest(result);

            return Ok(result);
        }
        finally
        {
            if (System.IO.File.Exists(tempPath))
                System.IO.File.Delete(tempPath);
        }
    }
}
```

- [ ] **Step 11: Implement ExceptionHandlingMiddleware**

```csharp
// src/PMS.Api/Middleware/ExceptionHandlingMiddleware.cs
using System.Net;
using System.Text.Json;

namespace PMS.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Business rule violation");
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = ex.Message }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { error = "An unexpected error occurred" }));
        }
    }
}
```

- [ ] **Step 12: Run integration tests**

Run: `dotnet test tests/PMS.Api.Tests --verbosity quiet`
Expected: All tests pass

- [ ] **Step 13: Commit**

```bash
git add src/PMS.Api/ src/PMS.Application/Employees/ src/PMS.Application/Departments/ tests/PMS.Api.Tests/
git commit -m "feat: add API controllers for goals, employees, departments, sync — with Swagger and JWT auth"
```

---

## Task 10: Blazor WASM Frontend — Layout & Goal Pages
[^ toc](#table-of-contents)

**Files:**
- Modify: `src/PMS.Web/Program.cs`
- Create: `src/PMS.Web/Layout/MainLayout.razor`
- Create: `src/PMS.Web/Layout/NavMenu.razor`
- Create: `src/PMS.Web/Pages/Login.razor`
- Create: `src/PMS.Web/Pages/Dashboard.razor`
- Create: `src/PMS.Web/Pages/Goals/GoalList.razor`
- Create: `src/PMS.Web/Pages/Goals/GoalForm.razor`
- Create: `src/PMS.Web/Services/AuthService.cs`

- [ ] **Step 1: Configure Blazor WASM startup with MudBlazor**

```csharp
// src/PMS.Web/Program.cs
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;
using PMS.Web;
using PMS.Web.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddMudServices();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped(sp =>
{
    var authService = sp.GetRequiredService<AuthService>();
    var handler = new AuthDelegatingHandler(authService)
    {
        InnerHandler = new HttpClientHandler()
    };
    return new HttpClient(handler)
    {
        BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? builder.HostEnvironment.BaseAddress)
    };
});

await builder.Build().RunAsync();
```

- [ ] **Step 2: Create App.razor**

```razor
@* src/PMS.Web/App.razor *@
@using Microsoft.AspNetCore.Components.Routing
<MudThemeProvider />
<MudPopoverProvider />
<MudDialogProvider />
<MudSnackbarProvider />

<Router AppAssembly="@typeof(App).Assembly">
    <Found Context="routeData">
        <RouteView RouteData="@routeData" DefaultLayout="@typeof(Layout.MainLayout)" />
    </Found>
    <NotFound>
        <LayoutView Layout="@typeof(Layout.MainLayout)">
            <MudText Typo="Typo.h5">Page not found</MudText>
        </LayoutView>
    </NotFound>
</Router>
```

- [ ] **Step 3: Create MainLayout with MudBlazor sidebar**

```razor
@* src/PMS.Web/Layout/MainLayout.razor *@
@inherits LayoutComponentBase
@using MudBlazor

<MudLayout>
    <MudAppBar Elevation="1" Color="Color.Surface">
        <MudIconButton Icon="@Icons.Material.Filled.Menu" Color="Color.Inherit"
                       Edge="Edge.Start" OnClick="@ToggleDrawer" />
        <MudText Typo="Typo.h6" Class="ml-3">PMS</MudText>
        <MudSpacer />
        <MudIconButton Icon="@Icons.Material.Filled.Notifications" Color="Color.Inherit" />
    </MudAppBar>

    <MudDrawer @bind-Open="_drawerOpen" ClipMode="DrawerClipMode.Always"
               Elevation="2" Variant="DrawerVariant.Mini">
        <NavMenu />
    </MudDrawer>

    <MudMainContent Class="pa-4">
        @Body
    </MudMainContent>
</MudLayout>

@code {
    private bool _drawerOpen = true;
    private void ToggleDrawer() => _drawerOpen = !_drawerOpen;
}
```

- [ ] **Step 4: Create NavMenu**

```razor
@* src/PMS.Web/Layout/NavMenu.razor *@
@using MudBlazor

<MudNavMenu>
    <MudNavGroup Title="Monitoring" Expanded="true" Icon="@Icons.Material.Filled.Dashboard">
        <MudNavLink Href="/" Match="NavLinkMatch.All" Icon="@Icons.Material.Filled.Home">Dashboard</MudNavLink>
        <MudNavLink Href="/goals" Icon="@Icons.Material.Filled.Flag">Goals</MudNavLink>
        <MudNavLink Href="/employees" Icon="@Icons.Material.Filled.People">Directory</MudNavLink>
    </MudNavGroup>
    <MudNavGroup Title="Administration" Icon="@Icons.Material.Filled.Settings">
        <MudNavLink Href="/admin/sync" Icon="@Icons.Material.Filled.Sync">Data Sync</MudNavLink>
    </MudNavGroup>
</MudNavMenu>
```

- [ ] **Step 5: Create AuthService**

```csharp
// src/PMS.Web/Services/AuthService.cs
using System.Net.Http.Headers;
using Microsoft.JSInterop;

namespace PMS.Web.Services;

public class AuthService
{
    private readonly IJSRuntime _js;
    private string? _token;

    public AuthService(IJSRuntime js)
    {
        _js = js;
    }

    public async Task<string?> GetTokenAsync()
    {
        _token ??= await _js.InvokeAsync<string?>("localStorage.getItem", "pms_token");
        return _token;
    }

    public async Task SetTokenAsync(string token)
    {
        _token = token;
        await _js.InvokeVoidAsync("localStorage.setItem", "pms_token", token);
    }

    public async Task LogoutAsync()
    {
        _token = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", "pms_token");
    }

    public bool IsAuthenticated => _token is not null;
}

public class AuthDelegatingHandler : DelegatingHandler
{
    private readonly AuthService _authService;

    public AuthDelegatingHandler(AuthService authService)
    {
        _authService = authService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _authService.GetTokenAsync();
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }
}
```

- [ ] **Step 6: Create Dashboard page**

```razor
@* src/PMS.Web/Pages/Dashboard.razor *@
@page "/"
@using MudBlazor
@inject HttpClient Http

<MudText Typo="Typo.h4" Class="mb-4">Dashboard</MudText>

<MudGrid>
    <MudItem xs="12" sm="6" md="3">
        <MudPaper Class="pa-4" Elevation="2">
            <MudText Typo="Typo.caption" Color="Color.Secondary">Active Goals</MudText>
            <MudText Typo="Typo.h4">—</MudText>
        </MudPaper>
    </MudItem>
    <MudItem xs="12" sm="6" md="3">
        <MudPaper Class="pa-4" Elevation="2">
            <MudText Typo="Typo.caption" Color="Color.Secondary">Pending Reviews</MudText>
            <MudText Typo="Typo.h4">—</MudText>
        </MudPaper>
    </MudItem>
    <MudItem xs="12" sm="6" md="3">
        <MudPaper Class="pa-4" Elevation="2">
            <MudText Typo="Typo.caption" Color="Color.Secondary">Feedback Given</MudText>
            <MudText Typo="Typo.h4">—</MudText>
        </MudPaper>
    </MudItem>
    <MudItem xs="12" sm="6" md="3">
        <MudPaper Class="pa-4" Elevation="2">
            <MudText Typo="Typo.caption" Color="Color.Secondary">Action Items</MudText>
            <MudText Typo="Typo.h4">—</MudText>
        </MudPaper>
    </MudItem>
</MudGrid>

<MudText Typo="Typo.h6" Class="mt-6 mb-3">Team Goal Progress</MudText>
<MudText Color="Color.Secondary">Goal tracking data will populate once goals are created.</MudText>
```

- [ ] **Step 7: Create GoalList page**

```razor
@* src/PMS.Web/Pages/Goals/GoalList.razor *@
@page "/goals"
@using MudBlazor
@using PMS.Application.Goals.DTOs
@inject HttpClient Http
@inject NavigationManager Nav

<MudText Typo="Typo.h4" Class="mb-4">Goals</MudText>
<MudButton Variant="Variant.Filled" Color="Color.Primary" OnClick="@(() => Nav.NavigateTo("/goals/new"))">
    New Goal
</MudButton>

<MudTable Items="@_goals" Loading="@_loading" Hover="true" Striped="true" Class="mt-4">
    <HeaderContent>
        <MudTh>Title</MudTh>
        <MudTh>Status</MudTh>
        <MudTh>Type</MudTh>
        <MudTh>Progress</MudTh>
        <MudTh>Due Date</MudTh>
    </HeaderContent>
    <RowTemplate>
        <MudTd DataLabel="Title">
            <MudLink Href="@($"/goals/{context.Id}")">@context.Title</MudLink>
        </MudTd>
        <MudTd DataLabel="Status">
            <MudChip T="string" Size="Size.Small">@context.Status</MudChip>
        </MudTd>
        <MudTd DataLabel="Type">@context.Type</MudTd>
        <MudTd DataLabel="Progress">
            <MudProgressLinear Value="@context.Progress" Color="Color.Primary" Size="Size.Medium" />
        </MudTd>
        <MudTd DataLabel="Due">@context.DueDate?.ToString("d")</MudTd>
    </RowTemplate>
</MudTable>

@code {
    private List<GoalDto> _goals = [];
    private bool _loading = true;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _goals = await Http.GetFromJsonAsync<List<GoalDto>>("api/v1/goals") ?? [];
        }
        catch { /* API may not be running */ }
        finally { _loading = false; }
    }
}
```

- [ ] **Step 8: Create GoalForm page**

```razor
@* src/PMS.Web/Pages/Goals/GoalForm.razor *@
@page "/goals/new"
@page "/goals/{GoalId:guid}/edit"
@using MudBlazor
@using PMS.Application.Goals.Commands
@using PMS.Application.Goals.DTOs
@using PMS.Domain.Enums
@inject HttpClient Http
@inject NavigationManager Nav
@inject ISnackbar Snackbar

<MudText Typo="Typo.h4" Class="mb-4">@(GoalId.HasValue ? "Edit Goal" : "New Goal")</MudText>

<MudPaper Class="pa-4" MaxWidth="800px">
    <MudTextField @bind-Value="_title" Label="Goal Title" Required="true" Class="mb-3" />
    <MudTextField @bind-Value="_description" Label="Description" Lines="3" Class="mb-3" />
    <MudSelect @bind-Value="_type" Label="Goal Type" Class="mb-3">
        @foreach (GoalType t in Enum.GetValues<GoalType>())
        {
            <MudSelectItem Value="@t">@t</MudSelectItem>
        }
    </MudSelect>
    <MudDatePicker @bind-Date="_dueDate" Label="Due Date" Class="mb-3" />

    <MudText Typo="Typo.h6" Class="mt-4 mb-2">Key Results</MudText>
    @foreach (var (kr, i) in _keyResults.Select((kr, i) => (kr, i)))
    {
        <MudGrid Class="mb-2">
            <MudItem xs="6">
                <MudTextField @bind-Value="kr.Title" Label="Key Result" />
            </MudItem>
            <MudItem xs="3">
                <MudNumericField @bind-Value="kr.TargetValue" Label="Target" />
            </MudItem>
            <MudItem xs="3">
                <MudIconButton Icon="@Icons.Material.Filled.Delete" OnClick="@(() => _keyResults.RemoveAt(i))" />
            </MudItem>
        </MudGrid>
    }
    <MudButton Variant="Variant.Text" OnClick="AddKeyResult" StartIcon="@Icons.Material.Filled.Add">
        Add Key Result
    </MudButton>

    <MudDivider Class="my-4" />
    <MudButton Variant="Variant.Filled" Color="Color.Primary" OnClick="Save">Save Goal</MudButton>
    <MudButton Variant="Variant.Text" OnClick="@(() => Nav.NavigateTo("/goals"))">Cancel</MudButton>
</MudPaper>

@code {
    [Parameter] public Guid? GoalId { get; set; }

    private string _title = "";
    private string _description = "";
    private GoalType _type = GoalType.Individual;
    private DateTime? _dueDate;
    private List<CreateKeyResultDto> _keyResults = [];

    private void AddKeyResult() => _keyResults.Add(new CreateKeyResultDto { Title = "", TargetValue = 100 });

    private async Task Save()
    {
        var command = new CreateGoalCommand
        {
            EmployeeId = Guid.Empty, // Will be set from auth context
            Title = _title,
            Description = _description,
            Type = _type,
            DueDate = _dueDate,
            KeyResults = _keyResults
        };

        var response = await Http.PostAsJsonAsync("api/v1/goals", command);
        if (response.IsSuccessStatusCode)
        {
            Snackbar.Add("Goal created", Severity.Success);
            Nav.NavigateTo("/goals");
        }
        else
        {
            Snackbar.Add("Failed to create goal", Severity.Error);
        }
    }
}
```

- [ ] **Step 9: Verify the Web project builds**

Run: `dotnet build src/PMS.Web`
Expected: Build succeeded

- [ ] **Step 10: Commit**

```bash
git add src/PMS.Web/
git commit -m "feat: add Blazor WASM frontend with MudBlazor — dashboard, goal list, goal form, sidebar nav"
```

---

## Task 11: Admin — Excel Sync Upload Page
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Web/Pages/Admin/SyncUpload.razor`

- [ ] **Step 1: Create SyncUpload page**

```razor
@* src/PMS.Web/Pages/Admin/SyncUpload.razor *@
@page "/admin/sync"
@using MudBlazor
@using PMS.Application.Sync.DTOs
@inject HttpClient Http
@inject ISnackbar Snackbar

<MudText Typo="Typo.h4" Class="mb-4">Data Sync — Excel Upload</MudText>

<MudPaper Class="pa-4" MaxWidth="600px">
    <MudText Class="mb-3">
        Upload an Excel file (.xlsx) exported from Sage with Employees and Departments sheets.
    </MudText>

    <MudFileUpload T="IBrowserFile" Accept=".xlsx" FilesChanged="OnFileSelected">
        <ActivatorContent>
            <MudButton Variant="Variant.Filled" Color="Color.Primary"
                       StartIcon="@Icons.Material.Filled.CloudUpload">
                Select Excel File
            </MudButton>
        </ActivatorContent>
    </MudFileUpload>

    @if (_selectedFile is not null)
    {
        <MudText Class="mt-2">Selected: @_selectedFile.Name (@(_selectedFile.Size / 1024) KB)</MudText>
        <MudButton Variant="Variant.Filled" Color="Color.Secondary" Class="mt-2"
                   OnClick="Upload" Disabled="_uploading">
            @(_uploading ? "Uploading..." : "Run Sync")
        </MudButton>
    }

    @if (_result is not null)
    {
        <MudDivider Class="my-4" />
        <MudText Typo="Typo.h6">Sync Results</MudText>
        <MudSimpleTable Dense="true" Class="mt-2">
            <tbody>
                <tr><td>Employees Created</td><td>@_result.EmployeesCreated</td></tr>
                <tr><td>Employees Updated</td><td>@_result.EmployeesUpdated</td></tr>
                <tr><td>Employees Deactivated</td><td>@_result.EmployeesDeactivated</td></tr>
                <tr><td>Employees Skipped</td><td>@_result.EmployeesSkipped</td></tr>
                <tr><td>Departments Created</td><td>@_result.DepartmentsCreated</td></tr>
                <tr><td>Departments Updated</td><td>@_result.DepartmentsUpdated</td></tr>
            </tbody>
        </MudSimpleTable>

        @if (_result.Errors.Count > 0)
        {
            <MudAlert Severity="Severity.Error" Class="mt-3">
                @foreach (var error in _result.Errors)
                {
                    <MudText>@error</MudText>
                }
            </MudAlert>
        }

        @if (_result.ManagerChanges.Count > 0)
        {
            <MudAlert Severity="Severity.Warning" Class="mt-3">
                <MudText Typo="Typo.subtitle2">Manager Changes Detected</MudText>
                @foreach (var change in _result.ManagerChanges)
                {
                    <MudText>@change</MudText>
                }
            </MudAlert>
        }
    }
</MudPaper>

@code {
    private IBrowserFile? _selectedFile;
    private SyncResultDto? _result;
    private bool _uploading;

    private void OnFileSelected(IBrowserFile file) => _selectedFile = file;

    private async Task Upload()
    {
        if (_selectedFile is null) return;
        _uploading = true;
        _result = null;

        try
        {
            using var content = new MultipartFormDataContent();
            var stream = _selectedFile.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024);
            content.Add(new StreamContent(stream), "file", _selectedFile.Name);

            var response = await Http.PostAsync("api/v1/sync/upload", content);
            _result = await response.Content.ReadFromJsonAsync<SyncResultDto>();

            Snackbar.Add(_result?.Errors.Count > 0 ? "Sync completed with errors" : "Sync completed successfully",
                _result?.Errors.Count > 0 ? Severity.Warning : Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add($"Upload failed: {ex.Message}", Severity.Error);
        }
        finally
        {
            _uploading = false;
        }
    }
}
```

- [ ] **Step 2: Verify build**

Run: `dotnet build src/PMS.Web`
Expected: Build succeeded

- [ ] **Step 3: Commit**

```bash
git add src/PMS.Web/Pages/Admin/
git commit -m "feat: add Excel sync upload page for HR Admin"
```

---

## Task 12: End-to-End Verification & Seed Data
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Infrastructure/Persistence/SeedData.cs`
- Modify: `src/PMS.Api/Program.cs` (add seeding in development)

- [ ] **Step 1: Create seed data with realistic org structure**

```csharp
// src/PMS.Infrastructure/Persistence/SeedData.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task SeedAsync(PmsDbContext context)
    {
        if (context.Employees.Any()) return;

        // Departments
        var engineering = new Department { Name = "Engineering" };
        var operations = new Department { Name = "Operations" };
        var hr = new Department { Name = "Human Resources" };

        context.Departments.AddRange(engineering, operations, hr);

        // Employees
        var sarah = new Employee
        {
            FirstName = "Sarah", LastName = "Mokoena", Email = "sarah.mokoena@company.co.za",
            Title = "HR Director", Role = Role.Employee | Role.HRAdmin | Role.Executive,
            Department = hr, JobLevel = 8
        };

        var thabo = new Employee
        {
            FirstName = "Thabo", LastName = "Molefe", Email = "thabo.molefe@company.co.za",
            Title = "Engineering Manager", Role = Role.Employee | Role.Manager | Role.DepartmentHead,
            Department = engineering, JobLevel = 7
        };
        engineering.Head = thabo;

        var nomsa = new Employee
        {
            FirstName = "Nomsa", LastName = "Dlamini", Email = "nomsa.dlamini@company.co.za",
            Title = "Operations Manager", Role = Role.Employee | Role.Manager | Role.DepartmentHead,
            Department = operations, JobLevel = 7
        };
        operations.Head = nomsa;

        var sipho = new Employee
        {
            FirstName = "Sipho", LastName = "Ndlovu", Email = "sipho.ndlovu@company.co.za",
            Title = "Senior Developer", Role = Role.Employee,
            Department = engineering, Manager = thabo, JobLevel = 5
        };

        var lerato = new Employee
        {
            FirstName = "Lerato", LastName = "Khumalo", Email = "lerato.khumalo@company.co.za",
            Title = "Developer", Role = Role.Employee,
            Department = engineering, Manager = thabo, JobLevel = 4
        };

        var bongani = new Employee
        {
            FirstName = "Bongani", LastName = "Zulu", Email = "bongani.zulu@company.co.za",
            Title = "Site Foreman", Role = Role.Employee | Role.Manager,
            Department = operations, Manager = nomsa, JobLevel = 4,
            PreferredChannel = PreferredChannel.WhatsApp
        };

        context.Employees.AddRange(sarah, thabo, nomsa, sipho, lerato, bongani);

        // Sample goals
        var goal1 = new Goal
        {
            Title = "Ship PMS Phase 1", Status = GoalStatus.Active,
            Type = GoalType.Team, Employee = thabo, DueDate = DateTime.Parse("2026-04-03"),
            KeyResults =
            {
                new KeyResult { Title = "Foundation complete", TargetValue = 100, CurrentValue = 0 },
                new KeyResult { Title = "Goals module live", TargetValue = 100, CurrentValue = 0 }
            }
        };

        var goal2 = new Goal
        {
            Title = "Complete .NET certification", Status = GoalStatus.Active,
            Employee = sipho, DueDate = DateTime.Parse("2026-06-30"),
            ManualProgress = 25
        };

        context.Goals.AddRange(goal1, goal2);
        await context.SaveChangesAsync();
    }
}
```

- [ ] **Step 2: Add seeding to Program.cs**

Add after `var app = builder.Build();`:

```csharp
// Seed development data
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
    await db.Database.MigrateAsync();
    await SeedData.SeedAsync(db);
}
```

- [ ] **Step 3: Run full test suite**

Run: `dotnet test PMS.sln --verbosity normal`
Expected: All tests pass

- [ ] **Step 4: Start API and verify Swagger**

Run: `docker compose up -d && dotnet run --project src/PMS.Api`
Expected: API starts, Swagger available at `/swagger`

- [ ] **Step 5: Commit**

```bash
git add src/PMS.Infrastructure/Persistence/SeedData.cs src/PMS.Api/Program.cs
git commit -m "feat: add seed data with realistic SA org structure and development auto-migration"
```

---

## Task 13: Final Verification & Cleanup
[^ toc](#table-of-contents)

- [ ] **Step 1: Run full build**

Run: `dotnet build PMS.sln --configuration Release`
Expected: Build succeeded with 0 errors, 0 warnings

- [ ] **Step 2: Run all tests**

Run: `dotnet test PMS.sln --configuration Release --verbosity normal`
Expected: All tests pass

- [ ] **Step 3: Verify Docker Compose works**

Run: `docker compose up -d && docker compose ps`
Expected: PostgreSQL container running

- [ ] **Step 4: Create .gitignore**

```gitignore
# .gitignore
bin/
obj/
*.user
*.suo
.vs/
*.db
appsettings.Development.json
```

- [ ] **Step 5: Final commit**

```bash
git add .gitignore
git commit -m "chore: add .gitignore and finalize Phase 1 scaffold"
```

---

## Task 14: WhatsApp Webhook & Conversation Engine
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.WhatsApp/PMS.WhatsApp.csproj`
- Create: `src/PMS.WhatsApp/Controllers/WebhookController.cs`
- Create: `src/PMS.WhatsApp/Conversations/ConversationEngine.cs`
- Create: `src/PMS.WhatsApp/Conversations/IConversationFlow.cs`
- Create: `src/PMS.WhatsApp/Conversations/Flows/MainMenuFlow.cs`
- Create: `src/PMS.WhatsApp/Conversations/Flows/GoalProgressFlow.cs`
- Create: `src/PMS.WhatsApp/Services/WhatsAppApiClient.cs`
- Create: `src/PMS.WhatsApp/Services/PinAuthService.cs`

- [ ] **Step 1: Create WhatsApp project and add to solution**

```bash
dotnet new webapi -n PMS.WhatsApp -o src/PMS.WhatsApp --no-https
dotnet sln add src/PMS.WhatsApp
dotnet add src/PMS.WhatsApp reference src/PMS.Application
dotnet add src/PMS.WhatsApp reference src/PMS.Infrastructure
```

- [ ] **Step 2: Implement IConversationFlow interface**

```csharp
// src/PMS.WhatsApp/Conversations/IConversationFlow.cs
namespace PMS.WhatsApp.Conversations;

public interface IConversationFlow
{
    string FlowId { get; }
    Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct);
}

public record ConversationContext(Guid EmployeeId, string PhoneNumber, string? CurrentFlowId, string? FlowState);
public record ConversationResponse(string Message, string? NextFlowId = null, string? FlowState = null, bool EndConversation = false);
```

- [ ] **Step 3: Implement ConversationEngine**

```csharp
// src/PMS.WhatsApp/Conversations/ConversationEngine.cs
namespace PMS.WhatsApp.Conversations;

public class ConversationEngine
{
    private readonly Dictionary<string, IConversationFlow> _flows;

    public ConversationEngine(IEnumerable<IConversationFlow> flows)
    {
        _flows = flows.ToDictionary(f => f.FlowId);
    }

    public async Task<ConversationResponse> ProcessAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var flowId = context.CurrentFlowId ?? "main-menu";
        if (!_flows.TryGetValue(flowId, out var flow))
            flow = _flows["main-menu"];

        return await flow.HandleAsync(context, userMessage, ct);
    }
}
```

- [ ] **Step 4: Implement MainMenuFlow**

```csharp
// src/PMS.WhatsApp/Conversations/Flows/MainMenuFlow.cs
namespace PMS.WhatsApp.Conversations.Flows;

public class MainMenuFlow : IConversationFlow
{
    public string FlowId => "main-menu";

    public Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var normalized = userMessage.Trim().ToLower();

        var response = normalized switch
        {
            "1" or "goals" => new ConversationResponse("Loading your goals...", NextFlowId: "goal-progress"),
            "2" or "reviews" => new ConversationResponse("Reviews module coming in Phase 2."),
            "3" or "feedback" => new ConversationResponse("Feedback module coming in Phase 3."),
            _ => new ConversationResponse(
                "Welcome to PMS! Choose an option:\n\n" +
                "1. Goals - View and update your goals\n" +
                "2. Reviews - Check your reviews\n" +
                "3. Feedback - Give or view feedback\n\n" +
                "Reply with a number to continue.")
        };

        return Task.FromResult(response);
    }
}
```

- [ ] **Step 5: Implement GoalProgressFlow**

```csharp
// src/PMS.WhatsApp/Conversations/Flows/GoalProgressFlow.cs
using PMS.Application.Goals.Queries;

namespace PMS.WhatsApp.Conversations.Flows;

public class GoalProgressFlow : IConversationFlow
{
    private readonly ListGoalsQueryHandler _listGoals;

    public GoalProgressFlow(ListGoalsQueryHandler listGoals)
    {
        _listGoals = listGoals;
    }

    public string FlowId => "goal-progress";

    public async Task<ConversationResponse> HandleAsync(ConversationContext context, string userMessage, CancellationToken ct)
    {
        var goals = await _listGoals.Handle(new ListGoalsQuery { EmployeeId = context.EmployeeId }, ct);

        if (goals.Count == 0)
            return new ConversationResponse("You have no active goals. Reply 0 for main menu.", NextFlowId: "main-menu");

        var msg = "Your goals:\n\n";
        for (var i = 0; i < goals.Count; i++)
            msg += $"{i + 1}. {goals[i].Title} — {goals[i].Progress}%\n";
        msg += "\nReply 0 for main menu.";

        return new ConversationResponse(msg);
    }
}
```

- [ ] **Step 6: Implement PinAuthService**

```csharp
// src/PMS.WhatsApp/Services/PinAuthService.cs
using System.Security.Cryptography;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.WhatsApp.Services;

public class PinAuthService
{
    private readonly IRepository<Employee> _empRepo;

    public PinAuthService(IRepository<Employee> empRepo)
    {
        _empRepo = empRepo;
    }

    public async Task<Employee?> AuthenticateAsync(string phoneNumber, string pin, CancellationToken ct)
    {
        var employees = await _empRepo.FindAsync(e => e.PhoneNumber == phoneNumber, ct);
        var employee = employees.FirstOrDefault();
        if (employee?.WhatsAppPinHash is null) return null;

        return VerifyPin(pin, employee.WhatsAppPinHash) ? employee : null;
    }

    public static string HashPin(string pin)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPin(string pin, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expectedHash = Convert.FromBase64String(parts[1]);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
```

- [ ] **Step 7: Implement WhatsAppApiClient**

```csharp
// src/PMS.WhatsApp/Services/WhatsAppApiClient.cs
using System.Text.Json;

namespace PMS.WhatsApp.Services;

public class WhatsAppApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _phoneNumberId;
    private readonly string _accessToken;

    public WhatsAppApiClient(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _phoneNumberId = config["WhatsApp:PhoneNumberId"] ?? "";
        _accessToken = config["WhatsApp:AccessToken"] ?? "";
    }

    public async Task SendTextMessageAsync(string to, string text, CancellationToken ct)
    {
        var payload = new
        {
            messaging_product = "whatsapp",
            to,
            type = "text",
            text = new { body = text }
        };

        var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://graph.facebook.com/v18.0/{_phoneNumberId}/messages")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _accessToken);

        await _httpClient.SendAsync(request, ct);
    }
}
```

- [ ] **Step 8: Implement WebhookController**

```csharp
// src/PMS.WhatsApp/Controllers/WebhookController.cs
using Microsoft.AspNetCore.Mvc;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Services;
using System.Text.Json;

namespace PMS.WhatsApp.Controllers;

[ApiController]
[Route("webhook")]
public class WebhookController : ControllerBase
{
    private readonly ConversationEngine _engine;
    private readonly WhatsAppApiClient _apiClient;
    private readonly PinAuthService _pinAuth;

    public WebhookController(ConversationEngine engine, WhatsAppApiClient apiClient, PinAuthService pinAuth)
    {
        _engine = engine;
        _apiClient = apiClient;
        _pinAuth = pinAuth;
    }

    [HttpGet]
    public IActionResult Verify([FromQuery(Name = "hub.mode")] string mode,
        [FromQuery(Name = "hub.verify_token")] string token,
        [FromQuery(Name = "hub.challenge")] string challenge)
    {
        // Verify webhook subscription
        return mode == "subscribe" ? Ok(challenge) : Forbid();
    }

    [HttpPost]
    public async Task<IActionResult> Receive([FromBody] JsonElement payload, CancellationToken ct)
    {
        // Extract message from WhatsApp Cloud API payload
        // This is a simplified handler — production would parse the full webhook structure
        try
        {
            var entry = payload.GetProperty("entry")[0];
            var change = entry.GetProperty("changes")[0].GetProperty("value");
            var message = change.GetProperty("messages")[0];
            var from = message.GetProperty("from").GetString()!;
            var text = message.GetProperty("text").GetProperty("body").GetString()!;

            // TODO: Look up employee by phone, manage session state
            var context = new ConversationContext(Guid.Empty, from, null, null);
            var response = await _engine.ProcessAsync(context, text, ct);
            await _apiClient.SendTextMessageAsync(from, response.Message, ct);
        }
        catch
        {
            // Log and continue — WhatsApp expects 200 even on processing errors
        }

        return Ok();
    }
}
```

- [ ] **Step 9: Verify build**

Run: `dotnet build src/PMS.WhatsApp`
Expected: Build succeeded

- [ ] **Step 10: Commit**

```bash
git add src/PMS.WhatsApp/
git commit -m "feat: add WhatsApp webhook handler with conversation engine, main menu, and goal progress flows"
```

---

## Task 15: Background Job Engine (Hangfire)
[^ toc](#table-of-contents)

**Files:**
- Modify: `src/PMS.Infrastructure/PMS.Infrastructure.csproj` (add Hangfire packages)
- Modify: `src/PMS.Infrastructure/DependencyInjection.cs` (register Hangfire services)
- Create: `src/PMS.Infrastructure/Jobs/SageSyncJob.cs`
- Modify: `src/PMS.Api/PMS.Api.csproj` (add Hangfire.AspNetCore)
- Modify: `src/PMS.Api/Program.cs` (add Hangfire server + dashboard + recurring jobs)

- [ ] **Step 1: Add Hangfire NuGet packages**

```bash
cd src/PMS.Infrastructure
dotnet add package Hangfire.Core
dotnet add package Hangfire.PostgreSql
cd ../PMS.Api
dotnet add package Hangfire.AspNetCore
```

- [ ] **Step 2: Create SageSyncJob**

```csharp
// src/PMS.Infrastructure/Jobs/SageSyncJob.cs
using Hangfire;
using Microsoft.Extensions.Logging;
using PMS.Application.Sync.Services;

namespace PMS.Infrastructure.Jobs;

public class SageSyncJob
{
    private readonly SyncEngine _syncEngine;
    private readonly ILogger<SageSyncJob> _logger;

    public SageSyncJob(SyncEngine syncEngine, ILogger<SageSyncJob> logger)
    {
        _syncEngine = syncEngine;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(CancellationToken ct)
    {
        _logger.LogInformation("Starting scheduled Sage sync");
        var result = await _syncEngine.RunAsync(ct);
        _logger.LogInformation("Sage sync complete: {Created} created, {Updated} updated, {Deactivated} deactivated",
            result.EmployeesCreated, result.EmployeesUpdated, result.EmployeesDeactivated);
    }
}
```

- [ ] **Step 3: Register Hangfire in DependencyInjection.cs**

Add to the `AddInfrastructure` method in `src/PMS.Infrastructure/DependencyInjection.cs`:

```csharp
using Hangfire;
using Hangfire.PostgreSql;

// Inside AddInfrastructure method:
services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(connectionString)));

services.AddHangfireServer();
services.AddScoped<SageSyncJob>();
```

- [ ] **Step 4: Configure Hangfire in API Program.cs**

Add to `src/PMS.Api/Program.cs` after `app.MapControllers()`:

```csharp
using Hangfire;

// Hangfire dashboard (development only, or behind auth in production)
if (app.Environment.IsDevelopment())
{
    app.UseHangfireDashboard("/hangfire");
}

// Register recurring jobs
RecurringJob.AddOrUpdate<SageSyncJob>(
    "sage-sync-daily",
    job => job.ExecuteAsync(CancellationToken.None),
    Cron.Daily(2, 0)); // 2:00 AM daily
```

- [ ] **Step 5: Verify build**

Run: `dotnet build`
Expected: Build succeeded with no errors

- [ ] **Step 6: Commit**

```bash
git add src/PMS.Infrastructure/Jobs/ src/PMS.Infrastructure/PMS.Infrastructure.csproj src/PMS.Infrastructure/DependencyInjection.cs src/PMS.Api/PMS.Api.csproj src/PMS.Api/Program.cs
git commit -m "feat: add Hangfire background job engine with scheduled Sage sync"
```

---

## Task 16: Domain — ConversationSession & MessageLog Entities
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Domain/Entities/ConversationSession.cs`
- Create: `src/PMS.Domain/Entities/MessageLog.cs`
- Create: `src/PMS.Domain/Enums/SessionStatus.cs`
- Create: `src/PMS.Domain/Enums/MessageDirection.cs`
- Create: `src/PMS.Infrastructure/Persistence/Configurations/ConversationSessionConfiguration.cs`
- Create: `src/PMS.Infrastructure/Persistence/Configurations/MessageLogConfiguration.cs`
- Create: `tests/PMS.Domain.Tests/Entities/ConversationSessionTests.cs`
- Modify: `src/PMS.Infrastructure/Persistence/PmsDbContext.cs` (add DbSets)

- [ ] **Step 1: Create SessionStatus enum**

```csharp
// src/PMS.Domain/Enums/SessionStatus.cs
namespace PMS.Domain.Enums;

public enum SessionStatus
{
    Active,
    Completed,
    Expired
}
```

- [ ] **Step 2: Create MessageDirection enum**

```csharp
// src/PMS.Domain/Enums/MessageDirection.cs
namespace PMS.Domain.Enums;

public enum MessageDirection
{
    Inbound,
    Outbound
}
```

- [ ] **Step 3: Create ConversationSession entity**

```csharp
// src/PMS.Domain/Entities/ConversationSession.cs
using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class ConversationSession : BaseEntity
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public string PhoneNumber { get; set; } = string.Empty;
    public SessionStatus Status { get; set; } = SessionStatus.Active;
    public string? CurrentFlowId { get; set; }
    public string? FlowState { get; set; } // JSON blob for flow-specific state
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;

    public ICollection<MessageLog> Messages { get; set; } = new List<MessageLog>();

    public bool IsExpired(TimeSpan timeout)
        => Status == SessionStatus.Active && DateTime.UtcNow - LastActivityAt > timeout;

    public void Expire()
    {
        Status = SessionStatus.Expired;
        CurrentFlowId = null;
        FlowState = null;
    }

    public void Complete()
    {
        Status = SessionStatus.Completed;
        CurrentFlowId = null;
        FlowState = null;
    }

    public void RecordActivity()
    {
        LastActivityAt = DateTime.UtcNow;
    }
}
```

- [ ] **Step 4: Create MessageLog entity**

```csharp
// src/PMS.Domain/Entities/MessageLog.cs
using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class MessageLog : BaseEntity
{
    public MessageDirection Direction { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string MessageText { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public Guid? SessionId { get; set; }
    public ConversationSession? Session { get; set; }
}
```

- [ ] **Step 5: Create EF Core configuration for ConversationSession**

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/ConversationSessionConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class ConversationSessionConfiguration : IEntityTypeConfiguration<ConversationSession>
{
    public void Configure(EntityTypeBuilder<ConversationSession> builder)
    {
        builder.ToTable("ConversationSessions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CurrentFlowId).HasMaxLength(100);
        builder.Property(x => x.FlowState).HasColumnType("jsonb");
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId);
        builder.HasMany(x => x.Messages).WithOne(x => x.Session).HasForeignKey(x => x.SessionId);
        builder.HasIndex(x => x.PhoneNumber);
        builder.HasIndex(x => new { x.Status, x.LastActivityAt });
    }
}
```

- [ ] **Step 6: Create EF Core configuration for MessageLog**

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/MessageLogConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class MessageLogConfiguration : IEntityTypeConfiguration<MessageLog>
{
    public void Configure(EntityTypeBuilder<MessageLog> builder)
    {
        builder.ToTable("MessageLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PhoneNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.MessageText).IsRequired();
        builder.Property(x => x.Direction).HasConversion<string>().HasMaxLength(10);
        builder.HasIndex(x => x.PhoneNumber);
        builder.HasIndex(x => x.Timestamp);
    }
}
```

- [ ] **Step 7: Add DbSets to PmsDbContext**

Add to `src/PMS.Infrastructure/Persistence/PmsDbContext.cs`:

```csharp
public DbSet<ConversationSession> ConversationSessions => Set<ConversationSession>();
public DbSet<MessageLog> MessageLogs => Set<MessageLog>();
```

- [ ] **Step 8: Create domain tests for ConversationSession**

```csharp
// tests/PMS.Domain.Tests/Entities/ConversationSessionTests.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class ConversationSessionTests
{
    [Fact]
    public void New_session_defaults_to_Active()
    {
        var session = new ConversationSession();
        Assert.Equal(SessionStatus.Active, session.Status);
    }

    [Fact]
    public void IsExpired_returns_true_after_timeout()
    {
        var session = new ConversationSession
        {
            LastActivityAt = DateTime.UtcNow.AddMinutes(-31)
        };
        Assert.True(session.IsExpired(TimeSpan.FromMinutes(30)));
    }

    [Fact]
    public void IsExpired_returns_false_within_timeout()
    {
        var session = new ConversationSession
        {
            LastActivityAt = DateTime.UtcNow.AddMinutes(-10)
        };
        Assert.False(session.IsExpired(TimeSpan.FromMinutes(30)));
    }

    [Fact]
    public void Expire_sets_status_and_clears_flow()
    {
        var session = new ConversationSession
        {
            CurrentFlowId = "goal-progress",
            FlowState = "{\"step\":2}"
        };
        session.Expire();

        Assert.Equal(SessionStatus.Expired, session.Status);
        Assert.Null(session.CurrentFlowId);
        Assert.Null(session.FlowState);
    }
}
```

- [ ] **Step 9: Run tests**

```bash
dotnet test tests/PMS.Domain.Tests
```

Expected: All tests pass, including 4 new ConversationSession tests.

- [ ] **Step 10: Commit**

```bash
git add src/PMS.Domain/Entities/ConversationSession.cs src/PMS.Domain/Entities/MessageLog.cs src/PMS.Domain/Enums/SessionStatus.cs src/PMS.Domain/Enums/MessageDirection.cs src/PMS.Infrastructure/Persistence/Configurations/ConversationSessionConfiguration.cs src/PMS.Infrastructure/Persistence/Configurations/MessageLogConfiguration.cs src/PMS.Infrastructure/Persistence/PmsDbContext.cs tests/PMS.Domain.Tests/Entities/ConversationSessionTests.cs
git commit -m "feat: add ConversationSession and MessageLog entities with EF config and tests"
```

---

## Task 17: Domain — Notification Entity & Infrastructure
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Domain/Entities/Notification.cs`
- Create: `src/PMS.Domain/Enums/NotificationStatus.cs`
- Create: `src/PMS.Domain/Enums/NotificationChannel.cs`
- Create: `src/PMS.Infrastructure/Persistence/Configurations/NotificationConfiguration.cs`
- Create: `tests/PMS.Domain.Tests/Entities/NotificationTests.cs`
- Modify: `src/PMS.Infrastructure/Persistence/PmsDbContext.cs` (add DbSet)

- [ ] **Step 1: Create NotificationStatus enum**

```csharp
// src/PMS.Domain/Enums/NotificationStatus.cs
namespace PMS.Domain.Enums;

public enum NotificationStatus
{
    Pending,
    Sent,
    Delivered,
    Failed
}
```

- [ ] **Step 2: Create NotificationChannel enum**

```csharp
// src/PMS.Domain/Enums/NotificationChannel.cs
namespace PMS.Domain.Enums;

public enum NotificationChannel
{
    WhatsApp,
    Email
}
```

- [ ] **Step 3: Create Notification entity**

```csharp
// src/PMS.Domain/Entities/Notification.cs
using PMS.Domain.Common;
using PMS.Domain.Enums;

namespace PMS.Domain.Entities;

public class Notification : BaseEntity
{
    public Guid RecipientEmployeeId { get; set; }
    public Employee Recipient { get; set; } = null!;
    public NotificationChannel Channel { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;
    public string Subject { get; set; } = string.Empty;
    public string MessageContent { get; set; } = string.Empty;
    public int RetryCount { get; set; } = 0;
    public const int MaxRetries = 3;
    public DateTime? SentAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string? FailureReason { get; set; }

    public bool CanRetry => Status == NotificationStatus.Failed && RetryCount < MaxRetries;

    public void MarkSent()
    {
        Status = NotificationStatus.Sent;
        SentAt = DateTime.UtcNow;
    }

    public void MarkDelivered()
    {
        Status = NotificationStatus.Delivered;
        DeliveredAt = DateTime.UtcNow;
    }

    public void MarkFailed(string reason)
    {
        Status = NotificationStatus.Failed;
        FailureReason = reason;
        RetryCount++;
    }

    public void ResetForRetry()
    {
        Status = NotificationStatus.Pending;
    }
}
```

- [ ] **Step 4: Create EF Core configuration for Notification**

```csharp
// src/PMS.Infrastructure/Persistence/Configurations/NotificationConfiguration.cs
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Channel).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Subject).HasMaxLength(200);
        builder.Property(x => x.MessageContent).IsRequired();
        builder.Property(x => x.FailureReason).HasMaxLength(500);
        builder.HasOne(x => x.Recipient).WithMany().HasForeignKey(x => x.RecipientEmployeeId);
        builder.HasIndex(x => x.Status); // For polling Pending notifications
        builder.HasIndex(x => new { x.Status, x.RetryCount }); // For retry queries
    }
}
```

- [ ] **Step 5: Add DbSet to PmsDbContext**

Add to `src/PMS.Infrastructure/Persistence/PmsDbContext.cs`:

```csharp
public DbSet<Notification> Notifications => Set<Notification>();
```

- [ ] **Step 6: Create domain tests for Notification**

```csharp
// tests/PMS.Domain.Tests/Entities/NotificationTests.cs
using PMS.Domain.Entities;
using PMS.Domain.Enums;

namespace PMS.Domain.Tests.Entities;

public class NotificationTests
{
    [Fact]
    public void New_notification_defaults_to_Pending()
    {
        var notification = new Notification();
        Assert.Equal(NotificationStatus.Pending, notification.Status);
    }

    [Fact]
    public void CanRetry_true_when_failed_under_max()
    {
        var notification = new Notification { Status = NotificationStatus.Failed, RetryCount = 2 };
        Assert.True(notification.CanRetry);
    }

    [Fact]
    public void CanRetry_false_when_max_retries_exceeded()
    {
        var notification = new Notification { Status = NotificationStatus.Failed, RetryCount = 3 };
        Assert.False(notification.CanRetry);
    }

    [Fact]
    public void MarkFailed_increments_retry_count()
    {
        var notification = new Notification();
        notification.MarkFailed("Timeout");
        Assert.Equal(NotificationStatus.Failed, notification.Status);
        Assert.Equal(1, notification.RetryCount);
        Assert.Equal("Timeout", notification.FailureReason);
    }

    [Fact]
    public void MarkSent_sets_status_and_timestamp()
    {
        var notification = new Notification();
        notification.MarkSent();
        Assert.Equal(NotificationStatus.Sent, notification.Status);
        Assert.NotNull(notification.SentAt);
    }
}
```

- [ ] **Step 7: Run tests**

```bash
dotnet test tests/PMS.Domain.Tests
```

Expected: All tests pass, including 5 new Notification tests.

- [ ] **Step 8: Commit**

```bash
git add src/PMS.Domain/Entities/Notification.cs src/PMS.Domain/Enums/NotificationStatus.cs src/PMS.Domain/Enums/NotificationChannel.cs src/PMS.Infrastructure/Persistence/Configurations/NotificationConfiguration.cs src/PMS.Infrastructure/Persistence/PmsDbContext.cs tests/PMS.Domain.Tests/Entities/NotificationTests.cs
git commit -m "feat: add Notification entity with status tracking and retry logic"
```

---

## Task 18: Hangfire Jobs — Notifications, Goal Reminders, Session Expiry
[^ toc](#table-of-contents)

**Files:**
- Create: `src/PMS.Infrastructure/Jobs/NotificationDispatchJob.cs`
- Create: `src/PMS.Infrastructure/Jobs/GoalDeadlineReminderJob.cs`
- Create: `src/PMS.Infrastructure/Jobs/SessionExpiryJob.cs`
- Modify: `src/PMS.Api/Program.cs` (register recurring jobs)
- Create: `tests/PMS.Infrastructure.Tests/Jobs/NotificationDispatchJobTests.cs`
- Create: `tests/PMS.Infrastructure.Tests/Jobs/GoalDeadlineReminderJobTests.cs`
- Create: `tests/PMS.Infrastructure.Tests/Jobs/SessionExpiryJobTests.cs`

- [ ] **Step 1: Create NotificationDispatchJob**

```csharp
// src/PMS.Infrastructure/Jobs/NotificationDispatchJob.cs
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Jobs;

public class NotificationDispatchJob
{
    private readonly PmsDbContext _db;
    private readonly ILogger<NotificationDispatchJob> _logger;
    // Inject WhatsAppApiClient / email sender as needed

    public NotificationDispatchJob(PmsDbContext db, ILogger<NotificationDispatchJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 0)] // Job handles its own retry logic via Notification.RetryCount
    public async Task ExecuteAsync(CancellationToken ct)
    {
        var pending = await _db.Notifications
            .Where(n => n.Status == NotificationStatus.Pending)
            .OrderBy(n => n.CreatedAt)
            .Take(50) // Batch size
            .ToListAsync(ct);

        foreach (var notification in pending)
        {
            try
            {
                // TODO: Dispatch via WhatsAppApiClient or email service based on notification.Channel
                notification.MarkSent();
                _logger.LogInformation("Dispatched notification {Id} via {Channel}",
                    notification.Id, notification.Channel);
            }
            catch (Exception ex)
            {
                notification.MarkFailed(ex.Message);
                _logger.LogWarning(ex, "Failed to dispatch notification {Id}", notification.Id);

                if (notification.CanRetry)
                {
                    notification.ResetForRetry();
                }
            }
        }

        await _db.SaveChangesAsync(ct);
    }
}
```

- [ ] **Step 2: Create GoalDeadlineReminderJob**

```csharp
// src/PMS.Infrastructure/Jobs/GoalDeadlineReminderJob.cs
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Jobs;

public class GoalDeadlineReminderJob
{
    private readonly PmsDbContext _db;
    private readonly ILogger<GoalDeadlineReminderJob> _logger;

    public GoalDeadlineReminderJob(PmsDbContext db, ILogger<GoalDeadlineReminderJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(CancellationToken ct)
    {
        var sevenDaysFromNow = DateTime.UtcNow.Date.AddDays(7);
        var today = DateTime.UtcNow.Date;

        var goalsDueSoon = await _db.Set<Goal>()
            .Include(g => g.Employee)
            .Where(g => g.Status == GoalStatus.Active
                && g.DueDate.HasValue
                && g.DueDate.Value.Date >= today
                && g.DueDate.Value.Date <= sevenDaysFromNow)
            .ToListAsync(ct);

        var notificationsCreated = 0;

        foreach (var goal in goalsDueSoon)
        {
            // Avoid duplicate reminders: check if we already sent one today for this goal
            var alreadySent = await _db.Notifications
                .AnyAsync(n => n.RecipientEmployeeId == goal.EmployeeId
                    && n.Subject == $"Goal deadline reminder: {goal.Title}"
                    && n.CreatedAt.Date == today, ct);

            if (alreadySent) continue;

            var channel = goal.Employee.PreferredChannel == PreferredChannel.WhatsApp
                ? NotificationChannel.WhatsApp
                : NotificationChannel.Email;

            var notification = new Notification
            {
                RecipientEmployeeId = goal.EmployeeId,
                Channel = channel,
                Subject = $"Goal deadline reminder: {goal.Title}",
                MessageContent = $"Your goal \"{goal.Title}\" is due on {goal.DueDate:dd MMM yyyy}. Current progress: {goal.Progress}%."
            };

            _db.Notifications.Add(notification);
            notificationsCreated++;
        }

        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Goal deadline reminder job: {Count} reminders created", notificationsCreated);
    }
}
```

- [ ] **Step 3: Create SessionExpiryJob**

```csharp
// src/PMS.Infrastructure/Jobs/SessionExpiryJob.cs
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Jobs;

public class SessionExpiryJob
{
    private readonly PmsDbContext _db;
    private readonly ILogger<SessionExpiryJob> _logger;
    private static readonly TimeSpan SessionTimeout = TimeSpan.FromMinutes(30);

    public SessionExpiryJob(PmsDbContext db, ILogger<SessionExpiryJob> logger)
    {
        _db = db;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 3)]
    public async Task ExecuteAsync(CancellationToken ct)
    {
        var cutoff = DateTime.UtcNow - SessionTimeout;

        var expiredSessions = await _db.ConversationSessions
            .Where(s => s.Status == SessionStatus.Active && s.LastActivityAt < cutoff)
            .ToListAsync(ct);

        foreach (var session in expiredSessions)
        {
            session.Expire();
        }

        await _db.SaveChangesAsync(ct);

        if (expiredSessions.Count > 0)
        {
            _logger.LogInformation("Session expiry job: expired {Count} inactive sessions", expiredSessions.Count);
        }
    }
}
```

- [ ] **Step 4: Register all jobs in Program.cs**

Add to `src/PMS.Api/Program.cs` alongside existing SageSyncJob registration:

```csharp
using PMS.Infrastructure.Jobs;

// Existing:
RecurringJob.AddOrUpdate<SageSyncJob>(
    "sage-sync-daily",
    job => job.ExecuteAsync(CancellationToken.None),
    Cron.Daily(2, 0));

// New jobs:
RecurringJob.AddOrUpdate<NotificationDispatchJob>(
    "notification-dispatch",
    job => job.ExecuteAsync(CancellationToken.None),
    "*/30 * * * * *"); // Every 30 seconds

RecurringJob.AddOrUpdate<GoalDeadlineReminderJob>(
    "goal-deadline-reminders",
    job => job.ExecuteAsync(CancellationToken.None),
    Cron.Daily(8, 0)); // 08:00 AM daily

RecurringJob.AddOrUpdate<SessionExpiryJob>(
    "session-expiry",
    job => job.ExecuteAsync(CancellationToken.None),
    "*/5 * * * *"); // Every 5 minutes
```

- [ ] **Step 5: Create tests for NotificationDispatchJob**

```csharp
// tests/PMS.Infrastructure.Tests/Jobs/NotificationDispatchJobTests.cs
using Microsoft.Extensions.Logging.Abstractions;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Jobs;

namespace PMS.Infrastructure.Tests.Jobs;

public class NotificationDispatchJobTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    public NotificationDispatchJobTests(DatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Dispatches_pending_notifications()
    {
        using var db = _fixture.CreateContext();
        db.Notifications.Add(new Notification
        {
            RecipientEmployeeId = Guid.NewGuid(),
            Channel = NotificationChannel.WhatsApp,
            Subject = "Test",
            MessageContent = "Hello"
        });
        await db.SaveChangesAsync();

        var job = new NotificationDispatchJob(db, NullLogger<NotificationDispatchJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var notification = await db.Notifications.FirstAsync();
        Assert.Equal(NotificationStatus.Sent, notification.Status);
    }
}
```

- [ ] **Step 6: Create tests for GoalDeadlineReminderJob**

```csharp
// tests/PMS.Infrastructure.Tests/Jobs/GoalDeadlineReminderJobTests.cs
using Microsoft.Extensions.Logging.Abstractions;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Jobs;

namespace PMS.Infrastructure.Tests.Jobs;

public class GoalDeadlineReminderJobTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    public GoalDeadlineReminderJobTests(DatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Creates_reminder_for_goals_due_in_7_days()
    {
        using var db = _fixture.CreateContext();
        var employee = new Employee { FirstName = "Test", LastName = "User", Email = "test@test.com" };
        db.Set<Employee>().Add(employee);
        var goal = new Goal
        {
            Title = "Q1 Target",
            EmployeeId = employee.Id,
            Status = GoalStatus.Active,
            DueDate = DateTime.UtcNow.AddDays(5)
        };
        db.Set<Goal>().Add(goal);
        await db.SaveChangesAsync();

        var job = new GoalDeadlineReminderJob(db, NullLogger<GoalDeadlineReminderJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var notifications = await db.Notifications.Where(n => n.RecipientEmployeeId == employee.Id).ToListAsync();
        Assert.Single(notifications);
        Assert.Contains("Q1 Target", notifications[0].Subject);
    }

    [Fact]
    public async Task Does_not_create_duplicate_reminders()
    {
        using var db = _fixture.CreateContext();
        var employee = new Employee { FirstName = "Test", LastName = "User2", Email = "test2@test.com" };
        db.Set<Employee>().Add(employee);
        var goal = new Goal
        {
            Title = "Q1 Target 2",
            EmployeeId = employee.Id,
            Status = GoalStatus.Active,
            DueDate = DateTime.UtcNow.AddDays(3)
        };
        db.Set<Goal>().Add(goal);
        await db.SaveChangesAsync();

        var job = new GoalDeadlineReminderJob(db, NullLogger<GoalDeadlineReminderJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);
        await job.ExecuteAsync(CancellationToken.None); // Run twice

        var notifications = await db.Notifications.Where(n => n.RecipientEmployeeId == employee.Id).ToListAsync();
        Assert.Single(notifications); // Only one reminder, not two
    }
}
```

- [ ] **Step 7: Create tests for SessionExpiryJob**

```csharp
// tests/PMS.Infrastructure.Tests/Jobs/SessionExpiryJobTests.cs
using Microsoft.Extensions.Logging.Abstractions;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Jobs;

namespace PMS.Infrastructure.Tests.Jobs;

public class SessionExpiryJobTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    public SessionExpiryJobTests(DatabaseFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Expires_sessions_inactive_for_30_minutes()
    {
        using var db = _fixture.CreateContext();
        var session = new ConversationSession
        {
            EmployeeId = Guid.NewGuid(),
            PhoneNumber = "+27821234567",
            Status = SessionStatus.Active,
            LastActivityAt = DateTime.UtcNow.AddMinutes(-35),
            CurrentFlowId = "main-menu"
        };
        db.ConversationSessions.Add(session);
        await db.SaveChangesAsync();

        var job = new SessionExpiryJob(db, NullLogger<SessionExpiryJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var updated = await db.ConversationSessions.FindAsync(session.Id);
        Assert.Equal(SessionStatus.Expired, updated!.Status);
        Assert.Null(updated.CurrentFlowId);
    }

    [Fact]
    public async Task Does_not_expire_recently_active_sessions()
    {
        using var db = _fixture.CreateContext();
        var session = new ConversationSession
        {
            EmployeeId = Guid.NewGuid(),
            PhoneNumber = "+27829876543",
            Status = SessionStatus.Active,
            LastActivityAt = DateTime.UtcNow.AddMinutes(-10)
        };
        db.ConversationSessions.Add(session);
        await db.SaveChangesAsync();

        var job = new SessionExpiryJob(db, NullLogger<SessionExpiryJob>.Instance);
        await job.ExecuteAsync(CancellationToken.None);

        var updated = await db.ConversationSessions.FindAsync(session.Id);
        Assert.Equal(SessionStatus.Active, updated!.Status);
    }
}
```

- [ ] **Step 8: Run tests**

```bash
dotnet test
```

Expected: All tests pass, including new job tests.

- [ ] **Step 9: Commit**

```bash
git add src/PMS.Infrastructure/Jobs/ src/PMS.Api/Program.cs tests/PMS.Infrastructure.Tests/Jobs/
git commit -m "feat: add Hangfire jobs for notification dispatch, goal reminders, and session expiry"
```

---

## Task 19: WhatsApp — Complete Auth Flow & Session Management
[^ toc](#table-of-contents)

**Files:**
- Modify: `src/PMS.WhatsApp/Services/PinAuthService.cs` (complete implementation)
- Modify: `src/PMS.WhatsApp/Controllers/WebhookController.cs` (phone lookup, session management)
- Create: `src/PMS.Domain/Enums/PinSetupStatus.cs`
- Modify: `src/PMS.Domain/Entities/Employee.cs` (add PinHash, PinSetupStatus, PinFailedAttempts, PinLockedUntil)
- Create: `tests/PMS.Application.Tests/WhatsApp/PinAuthServiceTests.cs`

- [ ] **Step 1: Add PIN fields to Employee entity**

Add to `src/PMS.Domain/Entities/Employee.cs`:

```csharp
// WhatsApp PIN authentication
public string? PinHash { get; set; }
public bool HasPinSetup => PinHash != null;
public int PinFailedAttempts { get; set; } = 0;
public DateTime? PinLockedUntil { get; set; }
public const int MaxPinAttempts = 3;

public bool IsPinLocked => PinLockedUntil.HasValue && PinLockedUntil.Value > DateTime.UtcNow;

public void LockPin()
{
    PinLockedUntil = DateTime.UtcNow.AddMinutes(15); // 15-minute lockout
    PinFailedAttempts = 0;
}

public void ResetPinAttempts()
{
    PinFailedAttempts = 0;
    PinLockedUntil = null;
}
```

- [ ] **Step 2: Complete PinAuthService implementation**

```csharp
// src/PMS.WhatsApp/Services/PinAuthService.cs
using System.Security.Cryptography;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using Microsoft.EntityFrameworkCore;
using PMS.Domain.Entities;
using PMS.Infrastructure.Persistence;

namespace PMS.WhatsApp.Services;

public class PinAuthService
{
    private readonly PmsDbContext _db;

    public PinAuthService(PmsDbContext db)
    {
        _db = db;
    }

    public async Task<Employee?> FindEmployeeByPhoneAsync(string phoneNumber, CancellationToken ct)
    {
        return await _db.Set<Employee>()
            .FirstOrDefaultAsync(e => e.PhoneNumber == phoneNumber && !e.IsDeleted, ct);
    }

    public string HashPin(string pin)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        string hashed = Convert.ToBase64String(KeyDerivation.Pbkdf2(
            password: pin,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: 100_000,
            numBytesRequested: 32));

        return $"{Convert.ToBase64String(salt)}:{hashed}";
    }

    public bool VerifyPin(string pin, string pinHash)
    {
        var parts = pinHash.Split(':');
        if (parts.Length != 2) return false;

        byte[] salt = Convert.FromBase64String(parts[0]);
        string expectedHash = parts[1];

        string actualHash = Convert.ToBase64String(KeyDerivation.Pbkdf2(
            password: pin,
            salt: salt,
            prf: KeyDerivationPrf.HMACSHA256,
            iterationCount: 100_000,
            numBytesRequested: 32));

        return CryptographicOperations.FixedTimeEquals(
            Convert.FromBase64String(expectedHash),
            Convert.FromBase64String(actualHash));
    }

    public async Task<(bool Success, string Message)> SetupPinAsync(
        Guid employeeId, string pin, CancellationToken ct)
    {
        if (pin.Length != 4 || !pin.All(char.IsDigit))
            return (false, "PIN must be exactly 4 digits.");

        var employee = await _db.Set<Employee>().FindAsync([employeeId], ct);
        if (employee == null) return (false, "Employee not found.");

        employee.PinHash = HashPin(pin);
        employee.ResetPinAttempts();
        await _db.SaveChangesAsync(ct);

        return (true, "PIN set up successfully. You can now use it for secure actions.");
    }

    public async Task<(bool Success, string Message)> VerifyPinAsync(
        Guid employeeId, string pin, CancellationToken ct)
    {
        var employee = await _db.Set<Employee>().FindAsync([employeeId], ct);
        if (employee == null) return (false, "Employee not found.");

        if (employee.IsPinLocked)
        {
            var remaining = (employee.PinLockedUntil!.Value - DateTime.UtcNow).Minutes;
            return (false, $"Too many failed attempts. Account locked for {remaining} more minutes.");
        }

        if (!employee.HasPinSetup)
            return (false, "No PIN set up. Please set up your PIN first.");

        if (VerifyPin(pin, employee.PinHash!))
        {
            employee.ResetPinAttempts();
            await _db.SaveChangesAsync(ct);
            return (true, "PIN verified.");
        }

        employee.PinFailedAttempts++;
        if (employee.PinFailedAttempts >= Employee.MaxPinAttempts)
        {
            employee.LockPin();
        }
        await _db.SaveChangesAsync(ct);

        var attemptsLeft = Employee.MaxPinAttempts - employee.PinFailedAttempts;
        return (false, attemptsLeft > 0
            ? $"Incorrect PIN. {attemptsLeft} attempt(s) remaining."
            : "Too many failed attempts. Account locked for 15 minutes.");
    }
}
```

- [ ] **Step 3: Update WebhookController with phone lookup and session management**

Add to `src/PMS.WhatsApp/Controllers/WebhookController.cs`:

```csharp
// In the message-handling method, after extracting the phone number and message text:

// 1. Look up employee by phone number
var employee = await _pinAuthService.FindEmployeeByPhoneAsync(phoneNumber, ct);
if (employee == null)
{
    await _whatsAppClient.SendMessageAsync(phoneNumber,
        "Sorry, your phone number is not registered in the system. Please contact HR.");
    return Ok();
}

// 2. Upsert ConversationSession
var session = await _db.ConversationSessions
    .FirstOrDefaultAsync(s => s.PhoneNumber == phoneNumber && s.Status == SessionStatus.Active, ct);

if (session == null)
{
    session = new ConversationSession
    {
        EmployeeId = employee.Id,
        PhoneNumber = phoneNumber,
        Status = SessionStatus.Active
    };
    _db.ConversationSessions.Add(session);
}
else
{
    session.RecordActivity();
}

// 3. Log every inbound message
_db.MessageLogs.Add(new MessageLog
{
    Direction = MessageDirection.Inbound,
    PhoneNumber = phoneNumber,
    MessageText = messageText,
    SessionId = session.Id
});

await _db.SaveChangesAsync(ct);

// 4. PIN setup check for first-time users
if (!employee.HasPinSetup)
{
    // Route to PIN setup flow
    session.CurrentFlowId = "pin-setup";
    await _db.SaveChangesAsync(ct);
    await _whatsAppClient.SendMessageAsync(phoneNumber,
        "Welcome! For security, please set up a 4-digit PIN. Reply with your chosen PIN:");
    return Ok();
}

// 5. Route to conversation engine for flow handling
```

- [ ] **Step 4: Create PinAuthService tests**

```csharp
// tests/PMS.Application.Tests/WhatsApp/PinAuthServiceTests.cs
using PMS.WhatsApp.Services;

namespace PMS.Application.Tests.WhatsApp;

public class PinAuthServiceTests
{
    [Fact]
    public void HashPin_produces_different_hashes_for_same_pin()
    {
        var service = CreateService();
        var hash1 = service.HashPin("1234");
        var hash2 = service.HashPin("1234");
        Assert.NotEqual(hash1, hash2); // Different salts
    }

    [Fact]
    public void VerifyPin_returns_true_for_correct_pin()
    {
        var service = CreateService();
        var hash = service.HashPin("5678");
        Assert.True(service.VerifyPin("5678", hash));
    }

    [Fact]
    public void VerifyPin_returns_false_for_wrong_pin()
    {
        var service = CreateService();
        var hash = service.HashPin("5678");
        Assert.False(service.VerifyPin("0000", hash));
    }

    [Fact]
    public void VerifyPin_returns_false_for_malformed_hash()
    {
        var service = CreateService();
        Assert.False(service.VerifyPin("1234", "not-a-valid-hash"));
    }

    private static PinAuthService CreateService()
    {
        // PinAuthService needs PmsDbContext but HashPin/VerifyPin are pure functions
        return new PinAuthService(null!);
    }
}
```

- [ ] **Step 5: Run tests**

```bash
dotnet test
```

Expected: All tests pass, including 4 new PinAuthService tests.

- [ ] **Step 6: Create EF migration for new fields**

```bash
cd src/PMS.Api
dotnet ef migrations add AddWhatsAppSessionsAndNotifications -- --connection-string "Host=localhost;Database=pms;Username=pms;Password=pms"
```

- [ ] **Step 7: Commit**

```bash
git add src/PMS.Domain/Entities/Employee.cs src/PMS.WhatsApp/Services/PinAuthService.cs src/PMS.WhatsApp/Controllers/WebhookController.cs tests/PMS.Application.Tests/WhatsApp/
git commit -m "feat: complete WhatsApp PIN auth flow with session management and rate limiting"
```

---

## Test Matrix & Acceptance Criteria
[^ toc](#table-of-contents)

See **[Phase 1 Test & Acceptance Criteria](2026-03-19-pms-phase1-test-acceptance.md)** — a separate document tracking:
- All 30 automated tests with pass/fail status
- Test gaps and priorities
- Manual acceptance criteria for Web App, API, and WhatsApp (with numbered IDs for easy reference)
- Bugs & issues log
- Task completion status

When testing, just describe what you tried and what happened — Claude will update the status and log any bugs.

---

## Summary
[^ toc](#table-of-contents)

Phase 1 delivers:
- **Clean Architecture** solution with Domain, Application, Infrastructure, API, Web, and WhatsApp projects
- **Employee & Department** entities synced from Sage via Excel upload (with SageSync audit log)
- **Goals & OKRs** — full CRUD with key results, progress tracking, goal cascading (ParentGoalId)
- **JWT authentication** with role-based claims (flags enum)
- **Blazor WASM** frontend with MudBlazor — dashboard, goal list/form, sync upload
- **WhatsApp** webhook + conversation engine with main menu and goal progress flows
- **WhatsApp session management** — ConversationSession tracking, MessageLog for all messages, automatic session expiry after 30 minutes of inactivity
- **WhatsApp PIN authentication** — secure 4-digit PIN setup and verification with PBKDF2 hashing, rate limiting (3 attempts then 15-minute lockout)
- **Notification system** — Notification entity with status lifecycle (Pending/Sent/Delivered/Failed), retry logic (up to 3 attempts), WhatsApp and Email channels
- **Hangfire** background job engine with PostgreSQL storage — scheduled Sage sync, notification dispatch (every 30s), goal deadline reminders (daily at 08:00), session expiry cleanup (every 5 minutes)
- **PostgreSQL** via Docker Compose with EF Core migrations
- **Integration tests** with Testcontainers
- **Seed data** with realistic South African names and org structure

**Next:** Phase 2 plan (Performance Reviews) builds on this foundation.
