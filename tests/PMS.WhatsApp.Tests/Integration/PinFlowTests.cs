using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Tests.Fixtures;

namespace PMS.WhatsApp.Tests.Integration;

public class PinFlowTests : IAsyncLifetime
{
    private readonly WhatsAppTestFixture _fixture;
    private readonly HttpClient _client;
    private WhatsAppTestFixture.SeedData _seed = null!;

    private const string Phone = "27123456789"; // Without +, as WhatsApp sends it

    public PinFlowTests()
    {
        _fixture = new WhatsAppTestFixture();
        _client = _fixture.CreateClient();
    }

    public async Task InitializeAsync()
    {
        _seed = await _fixture.SeedTestDataAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _fixture.DisposeAsync();
    }

    /// <summary>
    /// [WS4] First message prompts for PIN setup
    /// </summary>
    [Fact]
    public async Task WS4_First_message_prompts_for_pin()
    {
        _fixture.ClearCapturedMessages();

        var response = await _client.PostAsync("/webhook",
            WebhookPayloads.TextMessage(Phone, "hello"));

        Assert.True(response.IsSuccessStatusCode);

        // Should prompt for PIN setup
        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];
        var text = payload.GetProperty("text").GetProperty("body").GetString();
        Assert.Contains("4-digit PIN", text);

        // Session should have CurrentFlowId = "pin-setup"
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var session = await db.ConversationSessions
            .FirstOrDefaultAsync(s => s.PhoneNumber == "+" + Phone && s.Status == SessionStatus.Active);
        Assert.NotNull(session);
        Assert.Equal("pin-setup", session.CurrentFlowId);
    }

    /// <summary>
    /// [W3] Valid PIN creates PIN and shows menu
    /// </summary>
    [Fact]
    public async Task W3_Valid_pin_creates_pin_and_shows_menu()
    {
        _fixture.ClearCapturedMessages();

        // Step 1: First message triggers PIN setup prompt
        await _client.PostAsync("/webhook", WebhookPayloads.TextMessage(Phone, "hello"));

        _fixture.ClearCapturedMessages();

        // Step 2: Send a valid 4-digit PIN
        await _client.PostAsync("/webhook", WebhookPayloads.TextMessage(Phone, "1234"));

        // Should respond with a button message (welcome + menu)
        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        // The response should be an interactive button message
        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("button", interactiveType);

        // Verify body contains welcome text
        var bodyText = payload.GetProperty("interactive").GetProperty("body").GetProperty("text").GetString();
        Assert.Contains("Welcome to PMS", bodyText);

        // Verify buttons exist
        var buttons = payload.GetProperty("interactive").GetProperty("action").GetProperty("buttons");
        Assert.Equal(3, buttons.GetArrayLength());

        // Verify PIN was set in DB
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var employee = await db.Employees.FindAsync(_seed.EmployeeId);
        Assert.NotNull(employee);
        Assert.NotNull(employee.PinHash);
        Assert.True(employee.HasPinSetup);
    }

    /// <summary>
    /// [W3] Invalid PIN shows error
    /// </summary>
    [Fact]
    public async Task W3_Invalid_pin_shows_error()
    {
        _fixture.ClearCapturedMessages();

        // Step 1: First message triggers PIN setup prompt
        await _client.PostAsync("/webhook", WebhookPayloads.TextMessage(Phone, "hello"));

        _fixture.ClearCapturedMessages();

        // Step 2: Send an invalid PIN (not 4 digits)
        await _client.PostAsync("/webhook", WebhookPayloads.TextMessage(Phone, "abc"));

        // Should respond with an error text message
        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        var msgType = payload.GetProperty("type").GetString();
        Assert.Equal("text", msgType);

        var text = payload.GetProperty("text").GetProperty("body").GetString();
        Assert.Contains("4 digits", text, StringComparison.OrdinalIgnoreCase);

        // Employee should NOT have a PIN set
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var employee = await db.Employees.FindAsync(_seed.EmployeeId);
        Assert.NotNull(employee);
        Assert.Null(employee.PinHash);
    }
}
