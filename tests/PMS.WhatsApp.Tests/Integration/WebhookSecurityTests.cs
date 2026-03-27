using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Services;
using PMS.WhatsApp.Tests.Fixtures;

namespace PMS.WhatsApp.Tests.Integration;

/// <summary>
/// Security-focused tests for the WhatsApp webhook endpoint.
/// Covers verify token validation (SEC1), HMAC signature validation (SEC2/SEC3),
/// and AuthToken encryption at rest (SEC4).
/// </summary>
public class WebhookSecurityTests : IAsyncLifetime
{
    private WhatsAppTestFixture _fixture = null!;
    private HttpClient _client = null!;
    private WhatsAppTestFixture.SeedData _seed = null!;

    public async Task InitializeAsync()
    {
        _fixture = new WhatsAppTestFixture();
        _client = _fixture.CreateClient();
        _seed = await _fixture.SeedAuthenticatedEmployeeAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _fixture.DisposeAsync();
    }

    // --- SEC1: Webhook GET validates verify_token ---

    /// <summary>
    /// [SEC1] Webhook rejects mismatched verify token
    /// </summary>
    [Fact]
    public async Task SEC1_Webhook_rejects_wrong_verify_token()
    {
        var response = await _client.GetAsync(
            "/webhook?hub.mode=subscribe&hub.verify_token=wrong-token&hub.challenge=CHALLENGE_123");

        // Should not return 200 OK
        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// [SEC1] Webhook accepts correct verify token
    /// </summary>
    [Fact]
    public async Task SEC1_Webhook_accepts_correct_verify_token()
    {
        var response = await _client.GetAsync(
            "/webhook?hub.mode=subscribe&hub.verify_token=test-verify-token&hub.challenge=CHALLENGE_123");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("CHALLENGE_123", body);
    }

    /// <summary>
    /// [SEC1] Webhook rejects non-subscribe mode
    /// </summary>
    [Fact]
    public async Task SEC1_Webhook_rejects_non_subscribe_mode()
    {
        var response = await _client.GetAsync(
            "/webhook?hub.mode=unsubscribe&hub.verify_token=test-verify-token&hub.challenge=CHALLENGE_123");

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }

    // --- SEC2: Webhook POST rejects unsigned payloads when AppSecret is configured ---

    /// <summary>
    /// [SEC2] Webhook rejects unsigned POST payload
    /// </summary>
    [Fact]
    public async Task SEC2_Webhook_rejects_unsigned_payload()
    {
        // Create a fixture with AppSecret configured
        await using var signedFixture = new SignedWhatsAppTestFixture("test-app-secret-123");
        var signedClient = signedFixture.CreateClient();
        await signedFixture.SeedTestDataAsync();

        var content = WebhookPayloads.TextMessage("27999999999", "hello");

        // Post without X-Hub-Signature-256 header
        var response = await signedClient.PostAsync("/webhook", content);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    /// <summary>
    /// [SEC2] Webhook rejects invalid HMAC signature
    /// </summary>
    [Fact]
    public async Task SEC2_Webhook_rejects_invalid_signature()
    {
        await using var signedFixture = new SignedWhatsAppTestFixture("test-app-secret-123");
        var signedClient = signedFixture.CreateClient();
        await signedFixture.SeedTestDataAsync();

        var payloadJson = JsonSerializer.Serialize(new
        {
            entry = new[] { new { changes = new[] { new { value = new { statuses = new[] { new { id = "wamid.test", status = "delivered" } } } } } } }
        });
        var request = new HttpRequestMessage(HttpMethod.Post, "/webhook")
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Hub-Signature-256", "sha256=invalid_signature_here");

        var response = await signedClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // --- SEC3: Webhook POST accepts correctly signed payloads ---

    /// <summary>
    /// [SEC3] Webhook accepts correctly signed payload
    /// </summary>
    [Fact]
    public async Task SEC3_Webhook_accepts_signed_payload()
    {
        const string appSecret = "test-app-secret-456";
        await using var signedFixture = new SignedWhatsAppTestFixture(appSecret);
        var signedClient = signedFixture.CreateClient();
        await signedFixture.SeedTestDataAsync();

        // Build a status notification payload (simplest -- no employee lookup needed)
        var payloadJson = JsonSerializer.Serialize(new
        {
            entry = new[] { new { changes = new[] { new { value = new { statuses = new[] { new { id = "wamid.test", status = "delivered" } } } } } } }
        });

        // Compute valid HMAC
        var keyBytes = Encoding.UTF8.GetBytes(appSecret);
        var payloadBytes = Encoding.UTF8.GetBytes(payloadJson);
        using var hmac = new HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(payloadBytes);
        var signature = "sha256=" + Convert.ToHexStringLower(hash);

        var request = new HttpRequestMessage(HttpMethod.Post, "/webhook")
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("X-Hub-Signature-256", signature);

        var response = await signedClient.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    /// <summary>
    /// [SEC3] Webhook skips HMAC when AppSecret empty
    /// </summary>
    [Fact]
    public async Task SEC3_Webhook_skips_hmac_when_AppSecret_not_configured()
    {
        // Default fixture has empty AppSecret -- should accept without signature
        _fixture.ClearCapturedMessages();
        var content = WebhookPayloads.StatusNotification();
        var response = await _client.PostAsync("/webhook", content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // --- SEC4: ConversationSession.AuthToken is encrypted at rest ---

    /// <summary>
    /// [SEC4] AuthToken encrypted at rest in session
    /// </summary>
    [Fact]
    public async Task SEC4_AuthToken_encrypted_in_session()
    {
        // Use a fresh fixture to avoid state pollution from other tests
        await using var freshFixture = new WhatsAppTestFixture();
        var freshClient = freshFixture.CreateClient();
        var data = await freshFixture.SeedTestDataAsync(); // Employee without PIN

        freshFixture.ClearCapturedMessages();

        // Step 1: First message triggers PIN setup prompt
        var phone = data.PhoneNumber.TrimStart('+');
        var response = await freshClient.PostAsync("/webhook", WebhookPayloads.TextMessage(phone, "hello"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Step 2: Send a valid 4-digit PIN to complete setup
        // This triggers PIN setup + verify, which stores encrypted AuthToken
        freshFixture.ClearCapturedMessages();
        response = await freshClient.PostAsync("/webhook", WebhookPayloads.TextMessage(phone, "5678"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Read the session from the DB
        using var scope = freshFixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var session = await db.ConversationSessions
            .FirstOrDefaultAsync(s => s.PhoneNumber == data.PhoneNumber && s.Status == SessionStatus.Active);

        Assert.NotNull(session);
        Assert.NotNull(session.AuthToken);

        // The stored token should NOT be the raw JWT -- it should be encrypted
        Assert.NotEqual("fake-jwt-token-for-testing", session.AuthToken);

        // But we should be able to decrypt it back to the original
        var protector = freshFixture.GetDataProtector();
        var decrypted = protector.Unprotect(session.AuthToken);
        Assert.Equal("fake-jwt-token-for-testing", decrypted);
    }
}

/// <summary>
/// A test fixture variant that configures WhatsApp:AppSecret for HMAC validation tests.
/// </summary>
internal class SignedWhatsAppTestFixture : WebApplicationFactory<Program>
{
    private static readonly InMemoryDatabaseRoot _dbRoot = new();
    private readonly string _dbName = $"WhatsAppSignedTests_{Guid.NewGuid():N}";
    private readonly string _appSecret;

    public CapturingHandler MessageHandler { get; } = new();
    public FakePmsApiHandler PmsApiHandler { get; } = new();

    public SignedWhatsAppTestFixture(string appSecret)
    {
        _appSecret = appSecret;
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        PmsApiHandler.DatabaseName = _dbName;
        PmsApiHandler.DbRoot = _dbRoot;

        builder.ConfigureServices(services =>
        {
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

            services.AddHttpClient<WhatsAppApiClient>()
                .ConfigurePrimaryHttpMessageHandler(() => MessageHandler);

            services.AddHttpClient<PmsApiClient>()
                .ConfigurePrimaryHttpMessageHandler(() => PmsApiHandler);
        });

        builder.UseSetting("WhatsApp:PhoneNumberId", "TEST_PHONE_NUMBER_ID");
        builder.UseSetting("WhatsApp:AccessToken", "TEST_ACCESS_TOKEN");
        builder.UseSetting("WhatsApp:VerifyToken", "test-verify-token");
        builder.UseSetting("WhatsApp:AppSecret", _appSecret);
    }

    public async Task<WhatsAppTestFixture.SeedData> SeedTestDataAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();

        var department = new PMS.Domain.Entities.Department { Name = "Test Department" };
        db.Departments.Add(department);

        var employee = new PMS.Domain.Entities.Employee
        {
            FirstName = "Test",
            LastName = "Employee",
            Email = "test@test.co.za",
            PhoneNumber = "+27123456789",
            Role = PMS.Domain.Enums.Role.Employee,
            Status = PMS.Domain.Enums.EmployeeStatus.Active,
            DepartmentId = department.Id
        };
        db.Employees.Add(employee);

        await db.SaveChangesAsync();
        return new WhatsAppTestFixture.SeedData(employee.Id, employee.PhoneNumber, Guid.Empty, Guid.Empty, department.Id);
    }
}
