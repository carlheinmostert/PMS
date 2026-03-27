using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Tests.Fixtures;

namespace PMS.WhatsApp.Tests.Integration;

public class GoalFlowTests : IAsyncLifetime
{
    private readonly WhatsAppTestFixture _fixture;
    private readonly HttpClient _client;
    private WhatsAppTestFixture.SeedData _seed = null!;

    private const string Phone = "27123456789";

    public GoalFlowTests()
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
    /// [WA-GOALS] Goal progress shows list message
    /// </summary>
    [Fact]
    public async Task WA_GOALS_Progress_shows_list_message()
    {
        _fixture.ClearCapturedMessages();

        // Navigate to goal-progress via my_goals button
        await _client.PostAsync("/webhook",
            WebhookPayloads.ButtonReply(Phone, "my_goals", "My Goals"));

        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        // Should be a list message
        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("list", interactiveType);

        // Body should mention goals
        var bodyText = payload.GetProperty("interactive").GetProperty("body").GetProperty("text").GetString();
        Assert.Contains("goals", bodyText, StringComparison.OrdinalIgnoreCase);

        // Sections should contain goal rows
        var sections = payload.GetProperty("interactive").GetProperty("action").GetProperty("sections");
        Assert.True(sections.GetArrayLength() >= 1);

        var rows = sections[0].GetProperty("rows");
        // Should have at least 1 goal + 1 "Main Menu" row
        Assert.True(rows.GetArrayLength() >= 2);

        // First row should be our seeded goal
        var firstRowTitle = rows[0].GetProperty("title").GetString();
        Assert.Contains("Safety", firstRowTitle, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [WA-DETAIL] Select goal shows detail
    /// </summary>
    [Fact]
    public async Task WA_DETAIL_Select_goal_shows_detail()
    {
        _fixture.ClearCapturedMessages();

        // Step 1: Navigate to goal-progress
        await _client.PostAsync("/webhook",
            WebhookPayloads.ButtonReply(Phone, "my_goals", "My Goals"));

        _fixture.ClearCapturedMessages();

        // Step 2: Select the goal from the list (send goal GUID as list reply)
        await _client.PostAsync("/webhook",
            WebhookPayloads.ListReply(Phone, _seed.GoalId.ToString(), "Improve Safety Record"));

        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        // The goal detail flow shows a list message with actions
        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("list", interactiveType);

        // Body should contain goal title and progress info
        var bodyText = payload.GetProperty("interactive").GetProperty("body").GetProperty("text").GetString();
        Assert.Contains("Improve Safety Record", bodyText);

        // Should contain Key Results section since our goal has KRs
        Assert.Contains("Key Results", bodyText);
        Assert.Contains("Safety audits completed", bodyText);

        // Session flow state should be the goal ID
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var session = await db.ConversationSessions
            .FirstOrDefaultAsync(s => s.PhoneNumber == "+" + Phone && s.Status == SessionStatus.Active);
        Assert.NotNull(session);
        Assert.Equal("goal-detail", session.CurrentFlowId);
        Assert.Equal(_seed.GoalId.ToString(), session.FlowState);
    }

    /// <summary>
    /// [WA-UPDATE-KR] Update progress prompt for KR goal
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_KR_Prompt_for_kr_goal()
    {
        _fixture.ClearCapturedMessages();

        // Step 1: Navigate to goal-progress -> goal-detail
        await _client.PostAsync("/webhook",
            WebhookPayloads.ButtonReply(Phone, "my_goals", "My Goals"));
        await _client.PostAsync("/webhook",
            WebhookPayloads.ListReply(Phone, _seed.GoalId.ToString(), "Improve Safety Record"));

        _fixture.ClearCapturedMessages();

        // Step 3: Select "Update Progress" from goal-detail actions
        await _client.PostAsync("/webhook",
            WebhookPayloads.ListReply(Phone, "update_progress", "Update Progress"));

        // Goal has KRs, so should route to KR update flow and show KR list
        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("list", interactiveType);

        var bodyText = payload.GetProperty("interactive").GetProperty("body").GetProperty("text").GetString();
        Assert.Contains("key result", bodyText, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// [WA-UPDATE-KR] Submit KR progress updates goal
    /// </summary>
    [Fact]
    public async Task WA_UPDATE_KR_Submit_progress_updates_goal()
    {
        _fixture.ClearCapturedMessages();

        // Navigate: my_goals -> select goal -> update_progress -> select KR -> enter value
        await _client.PostAsync("/webhook",
            WebhookPayloads.ButtonReply(Phone, "my_goals", "My Goals"));
        await _client.PostAsync("/webhook",
            WebhookPayloads.ListReply(Phone, _seed.GoalId.ToString(), "Improve Safety Record"));
        await _client.PostAsync("/webhook",
            WebhookPayloads.ListReply(Phone, "update_progress", "Update Progress"));

        _fixture.ClearCapturedMessages();

        // Select the KR from the list
        await _client.PostAsync("/webhook",
            WebhookPayloads.ListReply(Phone, _seed.KeyResultId.ToString(), "Safety audits completed"));

        _fixture.ClearCapturedMessages();

        // Enter new value (7 out of target 10 = 70%)
        await _client.PostAsync("/webhook",
            WebhookPayloads.TextMessage(Phone, "7"));

        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        // Should confirm the update -- check for the response body
        // It chains back to goal-detail, so it shows the detail with updated progress
        var bodyProp = payload.TryGetProperty("interactive", out var interactive)
            ? interactive.GetProperty("body").GetProperty("text").GetString()
            : payload.GetProperty("text").GetProperty("body").GetString();

        // The response text should mention the update or show the goal detail
        Assert.NotNull(bodyProp);

        // Verify DB state: KR current value should be 7
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var kr = await db.KeyResults.FindAsync(_seed.KeyResultId);
        Assert.NotNull(kr);
        Assert.Equal(7m, kr.CurrentValue);
    }
}
