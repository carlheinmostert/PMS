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

    [Fact]
    public async Task Create_goal_returns_201()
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

    [Fact]
    public async Task Get_nonexistent_goal_returns_404()
    {
        var client = _fixture.CreateAuthenticatedClient(Guid.NewGuid(), Role.HRAdmin);
        var response = await client.GetAsync($"/api/v1/goals/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unauthenticated_request_returns_401()
    {
        var client = _fixture.CreateClient();
        var response = await client.GetAsync("/api/v1/goals");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
