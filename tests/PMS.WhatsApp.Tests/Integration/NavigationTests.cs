using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Tests.Fixtures;

namespace PMS.WhatsApp.Tests.Integration;

public class NavigationTests : IAsyncLifetime
{
    private readonly WhatsAppTestFixture _fixture;
    private readonly HttpClient _client;
    private WhatsAppTestFixture.SeedData _seed = null!;

    private const string Phone = "27123456789";

    public NavigationTests()
    {
        _fixture = new WhatsAppTestFixture();
        _client = _fixture.CreateClient();
    }

    public async Task InitializeAsync()
    {
        _seed = await _fixture.SeedAuthenticatedEmployeeAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _fixture.DisposeAsync();
    }

    /// <summary>
    /// [WA-NAV] Home from goal flow returns to menu
    /// </summary>
    [Fact]
    public async Task WA_NAV_Home_from_goal_flow_returns_to_menu()
    {
        _fixture.ClearCapturedMessages();

        // Navigate to goal-progress
        await _client.PostAsync("/webhook",
            WebhookPayloads.ButtonReply(Phone, "my_goals", "My Goals"));

        _fixture.ClearCapturedMessages();

        // Send "home" to return to main menu
        await _client.PostAsync("/webhook",
            WebhookPayloads.TextMessage(Phone, "home"));

        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        // Should be a button message with menu options
        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("button", interactiveType);

        var bodyText = payload.GetProperty("interactive").GetProperty("body").GetProperty("text").GetString();
        Assert.Contains("Welcome", bodyText, StringComparison.OrdinalIgnoreCase);

        // Session should be back to main-menu
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var session = await db.ConversationSessions
            .FirstOrDefaultAsync(s => s.PhoneNumber == "+" + Phone && s.Status == SessionStatus.Active);
        Assert.NotNull(session);
        Assert.Equal("main-menu", session.CurrentFlowId);
    }

    /// <summary>
    /// [WA-NAV] Back from goal detail returns to progress
    /// </summary>
    [Fact]
    public async Task WA_NAV_Back_from_goal_detail_returns_to_progress()
    {
        _fixture.ClearCapturedMessages();

        // Navigate: my_goals -> select goal
        await _client.PostAsync("/webhook",
            WebhookPayloads.ButtonReply(Phone, "my_goals", "My Goals"));
        await _client.PostAsync("/webhook",
            WebhookPayloads.ListReply(Phone, _seed.GoalId.ToString(), "Improve Safety Record"));

        _fixture.ClearCapturedMessages();

        // Send "back" to return to goal-progress
        await _client.PostAsync("/webhook",
            WebhookPayloads.TextMessage(Phone, "back"));

        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        // Should show the goals list (list message)
        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("list", interactiveType);

        // Session should be in goal-progress
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var session = await db.ConversationSessions
            .FirstOrDefaultAsync(s => s.PhoneNumber == "+" + Phone && s.Status == SessionStatus.Active);
        Assert.NotNull(session);
        Assert.Equal("goal-progress", session.CurrentFlowId);
    }

    /// <summary>
    /// [WS3] Message log created for inbound
    /// </summary>
    [Fact]
    public async Task WS3_Message_log_created_for_inbound()
    {
        _fixture.ClearCapturedMessages();

        // Send any message
        await _client.PostAsync("/webhook",
            WebhookPayloads.TextMessage(Phone, "hello"));

        // Verify MessageLog was created
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var logs = await db.MessageLogs
            .Where(m => m.PhoneNumber == "+" + Phone)
            .OrderByDescending(m => m.CreatedAt)
            .ToListAsync();

        Assert.True(logs.Count >= 1);

        var latest = logs[0];
        Assert.Equal(MessageDirection.Inbound, latest.Direction);
        Assert.Equal("hello", latest.MessageText);
        Assert.NotNull(latest.SessionId);
    }
}
