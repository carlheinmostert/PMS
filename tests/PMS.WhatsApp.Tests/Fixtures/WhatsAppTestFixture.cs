using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.WhatsApp.Tests.Fixtures;

/// <summary>
/// WebApplicationFactory for the WhatsApp webhook service.
/// Replaces PostgreSQL with EF Core InMemory and intercepts all outbound
/// HTTP calls from WhatsAppApiClient via a capturing DelegatingHandler.
/// </summary>
public class WhatsAppTestFixture : WebApplicationFactory<Program>
{
    private static readonly InMemoryDatabaseRoot _dbRoot = new();
    private readonly string _dbName = $"WhatsAppTests_{Guid.NewGuid():N}";

    public CapturingHandler MessageHandler { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove ALL EF Core registrations to avoid dual-provider conflict.
            var efDescriptors = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<PmsDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    d.ServiceType == typeof(PmsDbContext) ||
                    (d.ServiceType.FullName?.StartsWith("Microsoft.EntityFrameworkCore") == true))
                .ToList();
            foreach (var d in efDescriptors) services.Remove(d);

            services.AddDbContext<PmsDbContext>(options =>
                options.UseInMemoryDatabase(_dbName, _dbRoot));

            // Replace the named HttpClient for WhatsAppApiClient with our capturing handler.
            // Remove any existing HttpClient registrations for WhatsAppApiClient.
            var httpDescriptors = services
                .Where(d => d.ServiceType.FullName?.Contains("HttpMessageHandlerBuilder") == true)
                .ToList();

            services.AddHttpClient<PMS.WhatsApp.Services.WhatsAppApiClient>()
                .ConfigurePrimaryHttpMessageHandler(() => MessageHandler);
        });

        builder.UseSetting("WhatsApp:PhoneNumberId", "TEST_PHONE_NUMBER_ID");
        builder.UseSetting("WhatsApp:AccessToken", "TEST_ACCESS_TOKEN");
        builder.UseSetting("WhatsApp:VerifyToken", "test-verify-token");
    }

    /// <summary>
    /// Seeds the in-memory database with test data and returns the IDs.
    /// </summary>
    public async Task<SeedData> SeedTestDataAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();

        var department = new Department
        {
            Name = "Test Department"
        };
        db.Departments.Add(department);

        var employee = new Employee
        {
            FirstName = "Test",
            LastName = "Employee",
            Email = "test@test.co.za",
            PhoneNumber = "+27123456789",
            Role = Role.Employee,
            Status = EmployeeStatus.Active,
            DepartmentId = department.Id
        };
        db.Employees.Add(employee);

        var goal = new Goal
        {
            Title = "Improve Safety Record",
            Description = "Reduce incidents by 50%",
            Status = GoalStatus.Active,
            Type = GoalType.Individual,
            EmployeeId = employee.Id,
            DueDate = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Utc),
            ManualProgress = 25
        };
        db.Goals.Add(goal);

        var kr = new KeyResult
        {
            Title = "Safety audits completed",
            Unit = KeyResultUnit.Number,
            TargetValue = 10,
            CurrentValue = 3,
            GoalId = goal.Id
        };
        db.KeyResults.Add(kr);

        await db.SaveChangesAsync();

        return new SeedData(employee.Id, employee.PhoneNumber, goal.Id, kr.Id, department.Id);
    }

    /// <summary>
    /// Seeds an employee with a PIN already set up.
    /// </summary>
    public async Task<SeedData> SeedAuthenticatedEmployeeAsync()
    {
        var data = await SeedTestDataAsync();

        using var scope = Services.CreateScope();
        var pinAuth = scope.ServiceProvider.GetRequiredService<PMS.WhatsApp.Services.PinAuthService>();
        await pinAuth.SetupPinAsync(data.EmployeeId, "1234", CancellationToken.None);

        return data;
    }

    public void ClearCapturedMessages()
    {
        MessageHandler.CapturedRequests.Clear();
    }

    public record SeedData(Guid EmployeeId, string PhoneNumber, Guid GoalId, Guid KeyResultId, Guid DepartmentId);
}

/// <summary>
/// HttpMessageHandler that captures all outbound requests instead of sending them.
/// Returns 200 OK with a fake WhatsApp API response for every request.
/// </summary>
public class CapturingHandler : HttpMessageHandler
{
    public List<CapturedRequest> CapturedRequests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var content = request.Content?.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult() ?? "";
        CapturedRequests.Add(new CapturedRequest(
            request.Method,
            request.RequestUri?.ToString() ?? "",
            content));

        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"messages\":[{\"id\":\"wamid.test\"}]}", System.Text.Encoding.UTF8, "application/json")
        };
        return Task.FromResult(response);
    }

    /// <summary>
    /// Parses all captured request bodies as JSON and returns the deserialized payloads.
    /// </summary>
    public List<JsonElement> GetPayloads()
    {
        return CapturedRequests
            .Select(r => JsonSerializer.Deserialize<JsonElement>(r.Body))
            .ToList();
    }

    public record CapturedRequest(HttpMethod Method, string Url, string Body);
}
