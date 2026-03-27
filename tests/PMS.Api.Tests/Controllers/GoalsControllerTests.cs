using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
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
    private readonly ApiTestFixture _fixture;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public GoalsControllerTests(ApiTestFixture fixture)
    {
        _fixture = fixture;
    }

    /// <summary>
    /// [A3] Create goal returns 201
    /// </summary>
    [Fact]
    public async Task A3_Create_goal_returns_201()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();
        var emp = new Employee { FirstName = "Test", LastName = "User", Email = "test@co.za", Role = Role.HRAdmin };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(emp.Id, Role.HRAdmin);

        var command = new CreateGoalCommand
        {
            EmployeeId = emp.Id,
            Title = "Complete Phase 1",
            KeyResults = [new CreateKeyResultDto { Title = "Ship MVP", TargetValue = 100 }]
        };

        var response = await client.PostAsJsonAsync("/api/v1/goals", command, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var goal = await response.Content.ReadFromJsonAsync<GoalDetailDto>(JsonOptions);
        Assert.NotNull(goal);
        Assert.Equal("Complete Phase 1", goal.Title);
    }

    /// <summary>
    /// [A4] Get nonexistent goal returns 404
    /// </summary>
    [Fact]
    public async Task A4_Get_nonexistent_goal_returns_404()
    {
        var client = _fixture.CreateAuthenticatedClient(Guid.NewGuid(), Role.HRAdmin);
        var response = await client.GetAsync($"/api/v1/goals/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    /// <summary>
    /// [A20] Unauthenticated request returns 401
    /// </summary>
    [Fact]
    public async Task A20_Unauthenticated_request_returns_401()
    {
        var client = _fixture.CreateClient();
        var response = await client.GetAsync("/api/v1/goals");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// [A22] Employee sees only own goals
    /// </summary>
    [Fact]
    public async Task A22_Employee_sees_only_own_goals()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var emp1 = new Employee { FirstName = "Alice", LastName = "Own", Email = "alice.own@co.za", Role = Role.Employee };
        var emp2 = new Employee { FirstName = "Bob", LastName = "Other", Email = "bob.other@co.za", Role = Role.Employee };
        db.Employees.AddRange(emp1, emp2);

        var goal1 = new Goal { Title = "Alice Goal", EmployeeId = emp1.Id, Status = GoalStatus.Draft };
        var goal2 = new Goal { Title = "Bob Goal", EmployeeId = emp2.Id, Status = GoalStatus.Draft };
        db.Goals.AddRange(goal1, goal2);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(emp1.Id, Role.Employee);
        var response = await client.GetAsync("/api/v1/goals");
        response.EnsureSuccessStatusCode();

        var goals = await response.Content.ReadFromJsonAsync<List<GoalDto>>(JsonOptions);
        Assert.NotNull(goals);
        Assert.All(goals, g => Assert.Equal(emp1.Id, g.EmployeeId));
    }

    /// <summary>
    /// [A24] HRAdmin sees all goals
    /// </summary>
    [Fact]
    public async Task A24_HRAdmin_sees_all_goals()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var admin = new Employee { FirstName = "HR", LastName = "Admin", Email = "hr.admin.goals@co.za", Role = Role.HRAdmin };
        var emp = new Employee { FirstName = "Joe", LastName = "Worker", Email = "joe.worker@co.za", Role = Role.Employee };
        db.Employees.AddRange(admin, emp);

        var goal1 = new Goal { Title = "Admin Goal", EmployeeId = admin.Id, Status = GoalStatus.Draft };
        var goal2 = new Goal { Title = "Worker Goal", EmployeeId = emp.Id, Status = GoalStatus.Draft };
        db.Goals.AddRange(goal1, goal2);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(admin.Id, Role.HRAdmin);
        var response = await client.GetAsync("/api/v1/goals");
        response.EnsureSuccessStatusCode();

        var goals = await response.Content.ReadFromJsonAsync<List<GoalDto>>(JsonOptions);
        Assert.NotNull(goals);

        // HRAdmin should see at least both goals (may see more from other tests sharing the in-memory DB)
        Assert.Contains(goals, g => g.EmployeeId == admin.Id);
        Assert.Contains(goals, g => g.EmployeeId == emp.Id);
    }

    /// <summary>
    /// [A25] Employee list filtered by role
    /// </summary>
    [Fact]
    public async Task A25_Employee_list_filtered_by_role()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var emp = new Employee { FirstName = "Solo", LastName = "Emp", Email = "solo.emp@co.za", Role = Role.Employee };
        var other = new Employee { FirstName = "Other", LastName = "Person", Email = "other.person@co.za", Role = Role.Employee };
        db.Employees.AddRange(emp, other);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(emp.Id, Role.Employee);
        var response = await client.GetAsync("/api/v1/employees");
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var employees = JsonSerializer.Deserialize<List<JsonElement>>(json, JsonOptions);
        Assert.NotNull(employees);
        Assert.All(employees, e =>
        {
            var id = e.GetProperty("id").GetGuid();
            Assert.Equal(emp.Id, id);
        });
    }

    /// <summary>
    /// [A3] Create goal with boolean KR via API
    /// </summary>
    [Fact]
    public async Task A3_Create_goal_with_boolean_kr_via_api()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var emp = new Employee { FirstName = "Bool", LastName = "Creator", Email = "bool.creator@co.za", Role = Role.HRAdmin };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(emp.Id, Role.HRAdmin);

        var command = new CreateGoalCommand
        {
            EmployeeId = emp.Id,
            Title = "Boolean Goal",
            KeyResults = [new CreateKeyResultDto { Title = "Complete task", Unit = KeyResultUnit.Boolean, TargetValue = 10 }]
        };

        var response = await client.PostAsJsonAsync("/api/v1/goals", command, JsonOptions);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var goal = await response.Content.ReadFromJsonAsync<GoalDetailDto>(JsonOptions);
        Assert.NotNull(goal);
        var kr = Assert.Single(goal.KeyResults);
        Assert.Equal(KeyResultUnit.Boolean, kr.Unit);
        Assert.Equal(1, kr.TargetValue);
    }

    /// <summary>
    /// [A6] Update boolean KR clamps value
    /// </summary>
    [Fact]
    public async Task A6_Update_boolean_kr_clamps_value()
    {
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        await db.Database.EnsureCreatedAsync();

        var emp = new Employee { FirstName = "Bool", LastName = "Updater", Email = "bool.updater@co.za", Role = Role.HRAdmin };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var client = _fixture.CreateAuthenticatedClient(emp.Id, Role.HRAdmin);

        // Create a goal with a boolean KR first
        var createCmd = new CreateGoalCommand
        {
            EmployeeId = emp.Id,
            Title = "Clamp Goal",
            KeyResults = [new CreateKeyResultDto { Title = "Ship it", Unit = KeyResultUnit.Boolean, TargetValue = 1 }]
        };
        var createResponse = await client.PostAsJsonAsync("/api/v1/goals", createCmd, JsonOptions);
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<GoalDetailDto>(JsonOptions);
        Assert.NotNull(created);
        var krId = created.KeyResults.Single().Id;

        // Update with value 5 -- should clamp to 1
        var progressCmd = new UpdateGoalProgressCommand
        {
            GoalId = created.Id,
            KeyResultUpdates = [new KeyResultProgressUpdate(krId, 5)]
        };
        var updateResponse = await client.PutAsJsonAsync($"/api/v1/goals/{created.Id}/progress", progressCmd, JsonOptions);
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);

        // Verify the KR was clamped by re-fetching the goal
        var getResponse = await client.GetAsync($"/api/v1/goals/{created.Id}");
        getResponse.EnsureSuccessStatusCode();
        var detail = await getResponse.Content.ReadFromJsonAsync<GoalDetailDto>(JsonOptions);
        Assert.NotNull(detail);
        var updatedKr = detail.KeyResults.Single();
        Assert.Equal(1, updatedKr.CurrentValue);
        Assert.Equal(100, updatedKr.ProgressPercentage);
    }
}
