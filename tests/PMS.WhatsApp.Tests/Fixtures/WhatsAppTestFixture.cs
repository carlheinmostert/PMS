using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Auth;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Services;

namespace PMS.WhatsApp.Tests.Fixtures;

/// <summary>
/// WebApplicationFactory for the WhatsApp webhook service.
/// Replaces PostgreSQL with EF Core InMemory and intercepts all outbound
/// HTTP calls from WhatsAppApiClient via a capturing DelegatingHandler.
/// PmsApiClient HTTP calls are routed to a fake handler that reads from the same in-memory DB.
/// </summary>
public class WhatsAppTestFixture : WebApplicationFactory<Program>
{
    private static readonly InMemoryDatabaseRoot _dbRoot = new();
    private readonly string _dbName = $"WhatsAppTests_{Guid.NewGuid():N}";

    public CapturingHandler MessageHandler { get; } = new();
    public FakePmsApiHandler PmsApiHandler { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Share the DB name so the fake handler can create its own context options
        PmsApiHandler.DatabaseName = _dbName;
        PmsApiHandler.DbRoot = _dbRoot;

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

            // Register PinAuthService for test seeding (not needed by WhatsApp service itself)
            services.AddScoped<PinAuthService>();

            // Replace the named HttpClient for WhatsAppApiClient with our capturing handler.
            services.AddHttpClient<WhatsAppApiClient>()
                .ConfigurePrimaryHttpMessageHandler(() => MessageHandler);

            // Replace the named HttpClient for PmsApiClient with a fake handler
            // that simulates API responses from the same in-memory DB.
            services.AddHttpClient<PmsApiClient>()
                .ConfigurePrimaryHttpMessageHandler(() => PmsApiHandler);
        });

        builder.UseSetting("WhatsApp:PhoneNumberId", "TEST_PHONE_NUMBER_ID");
        builder.UseSetting("WhatsApp:AccessToken", "TEST_ACCESS_TOKEN");
        builder.UseSetting("WhatsApp:VerifyToken", "test-verify-token");
        builder.UseSetting("WhatsApp:AppSecret", "");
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
        var pinAuth = scope.ServiceProvider.GetRequiredService<PinAuthService>();
        await pinAuth.SetupPinAsync(data.EmployeeId, "1234", CancellationToken.None);

        return data;
    }

    public void ClearCapturedMessages()
    {
        MessageHandler.CapturedRequests.Clear();
    }

    /// <summary>
    /// Gets a data protector using the same purpose string as the WebhookController.
    /// </summary>
    public IDataProtector GetDataProtector()
    {
        return Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("PMS.WhatsApp.AuthToken");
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

/// <summary>
/// Fake HTTP handler that simulates PMS API responses by reading from the in-memory DB.
/// This avoids needing the real API running during integration tests.
/// Creates its own DbContext instances using the shared in-memory database.
/// </summary>
public class FakePmsApiHandler : HttpMessageHandler
{
    public string DatabaseName { get; set; } = "";
    public InMemoryDatabaseRoot? DbRoot { get; set; }

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private PmsDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<PmsDbContext>()
            .UseInMemoryDatabase(DatabaseName, DbRoot)
            .Options;
        return new PmsDbContext(options);
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var path = request.RequestUri?.AbsolutePath ?? "";
        var method = request.Method;

        using var db = CreateDbContext();

        // POST /api/v1/auth/whatsapp/lookup
        if (method == HttpMethod.Post && path == "/api/v1/auth/whatsapp/lookup")
        {
            var body = await request.Content!.ReadFromJsonAsync<LookupRequest>(ct);
            var employee = await db.Employees.FirstOrDefaultAsync(e => e.PhoneNumber == body!.PhoneNumber && !e.IsDeleted, ct);
            if (employee is null)
                return new HttpResponseMessage(HttpStatusCode.NotFound);

            return JsonResponse(new { employee.Id, employee.Email, FullName = employee.FullName, HasPinSetup = employee.HasPinSetup, employee.IsPinLocked });
        }

        // POST /api/v1/auth/whatsapp/pin-setup
        if (method == HttpMethod.Post && path == "/api/v1/auth/whatsapp/pin-setup")
        {
            var body = await request.Content!.ReadFromJsonAsync<PinSetupReq>(ct);
            var pinAuth = new PinAuthService(db, Microsoft.Extensions.Logging.Abstractions.NullLogger<PinAuthService>.Instance);
            var (success, message) = await pinAuth.SetupPinAsync(body!.EmployeeId, body.Pin, ct);
            return JsonResponse(new { Success = success, Message = message });
        }

        // POST /api/v1/auth/whatsapp/pin-verify
        if (method == HttpMethod.Post && path == "/api/v1/auth/whatsapp/pin-verify")
        {
            var body = await request.Content!.ReadFromJsonAsync<PinVerifyReq>(ct);
            var pinAuth = new PinAuthService(db, Microsoft.Extensions.Logging.Abstractions.NullLogger<PinAuthService>.Instance);
            var (success, message) = await pinAuth.VerifyPinAsync(body!.EmployeeId, body.Pin, ct);
            // In tests, return a fake token on success
            var token = success ? "fake-jwt-token-for-testing" : null;
            return JsonResponse(new { Success = success, Token = token, Message = message });
        }

        // GET /api/v1/goals
        if (method == HttpMethod.Get && path == "/api/v1/goals")
        {
            var goals = await db.Goals
                .Include(g => g.Employee)
                .Include(g => g.KeyResults)
                .Where(g => !g.IsDeleted)
                .ToListAsync(ct);

            var dtos = goals.Select(g => new
            {
                g.Id,
                g.Title,
                Status = g.Status,
                Type = g.Type,
                Progress = g.CalculatedProgress,
                g.DueDate,
                g.EmployeeId,
                EmployeeName = g.Employee.FullName,
                KeyResultCount = g.KeyResults.Count
            }).ToList();

            return JsonResponse(dtos);
        }

        // GET /api/v1/goals/{id}
        if (method == HttpMethod.Get && path.StartsWith("/api/v1/goals/") && !path.Contains("/progress"))
        {
            var idStr = path.Split('/').Last();
            if (!Guid.TryParse(idStr, out var goalId))
                return new HttpResponseMessage(HttpStatusCode.BadRequest);

            var goal = await db.Goals
                .Include(g => g.Employee)
                .Include(g => g.KeyResults)
                .FirstOrDefaultAsync(g => g.Id == goalId && !g.IsDeleted, ct);

            if (goal is null)
                return new HttpResponseMessage(HttpStatusCode.NotFound);

            var dto = new
            {
                goal.Id,
                goal.Title,
                goal.Description,
                Status = goal.Status,
                Type = goal.Type,
                goal.Weight,
                Progress = goal.CalculatedProgress,
                goal.DueDate,
                goal.EmployeeId,
                EmployeeName = goal.Employee.FullName,
                KeyResults = goal.KeyResults.Select(kr => new
                {
                    kr.Id,
                    kr.Title,
                    Unit = kr.Unit,
                    Status = kr.Status,
                    kr.TargetValue,
                    kr.CurrentValue,
                    ProgressPercentage = kr.ProgressPercentage
                }).ToList()
            };

            return JsonResponse(dto);
        }

        // PUT /api/v1/goals/{id}/progress
        if (method == HttpMethod.Put && path.EndsWith("/progress"))
        {
            var segments = path.Split('/');
            var idStr = segments[^2]; // second to last
            if (!Guid.TryParse(idStr, out var goalId))
                return new HttpResponseMessage(HttpStatusCode.BadRequest);

            var body = await request.Content!.ReadFromJsonAsync<ProgressUpdateReq>(ct);
            var goal = await db.Goals
                .Include(g => g.KeyResults)
                .FirstOrDefaultAsync(g => g.Id == goalId, ct);

            if (goal is null)
                return new HttpResponseMessage(HttpStatusCode.NotFound);

            if (body!.ManualProgress.HasValue)
                goal.ManualProgress = body.ManualProgress.Value;

            if (body.KeyResultUpdates is { Count: > 0 })
            {
                foreach (var update in body.KeyResultUpdates)
                {
                    var kr = goal.KeyResults.FirstOrDefault(k => k.Id == update.KeyResultId);
                    if (kr is not null)
                    {
                        kr.CurrentValue = kr.Unit == KeyResultUnit.Boolean
                            ? (update.CurrentValue >= 1 ? 1 : 0)
                            : update.CurrentValue;
                    }
                }
            }

            await db.SaveChangesAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    private static HttpResponseMessage JsonResponse(object data)
    {
        var json = JsonSerializer.Serialize(data, _jsonOptions);
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
        };
    }

    private record LookupRequest(string PhoneNumber);
    private record PinSetupReq(Guid EmployeeId, string Pin);
    private record PinVerifyReq(Guid EmployeeId, string Pin);
    private record ProgressUpdateReq(int? ManualProgress, List<KrUpdate>? KeyResultUpdates);
    private record KrUpdate(Guid KeyResultId, decimal CurrentValue);
}
