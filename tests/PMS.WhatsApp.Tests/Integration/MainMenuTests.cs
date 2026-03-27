using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Tests.Fixtures;

namespace PMS.WhatsApp.Tests.Integration;

public class MainMenuTests : IAsyncLifetime
{
    private readonly WhatsAppTestFixture _fixture;
    private readonly HttpClient _client;
    private WhatsAppTestFixture.SeedData _seed = null!;

    private const string Phone = "27123456789";

    public MainMenuTests()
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
    /// [WA-MENU] After PIN setup shows main menu buttons
    /// </summary>
    [Fact]
    public async Task WA_MENU_After_pin_setup_shows_buttons()
    {
        _fixture.ClearCapturedMessages();

        // Employee already has PIN -- first message should show main menu
        var response = await _client.PostAsync("/webhook",
            WebhookPayloads.TextMessage(Phone, "hello"));

        Assert.True(response.IsSuccessStatusCode);

        // Should send a button message with 3 menu options
        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("button", interactiveType);

        var buttons = payload.GetProperty("interactive").GetProperty("action").GetProperty("buttons");
        Assert.Equal(3, buttons.GetArrayLength());

        // Verify button IDs
        var buttonIds = new List<string>();
        foreach (var btn in buttons.EnumerateArray())
        {
            buttonIds.Add(btn.GetProperty("reply").GetProperty("id").GetString()!);
        }
        Assert.Contains("my_goals", buttonIds);
        Assert.Contains("my_reviews", buttonIds);
        Assert.Contains("my_feedback", buttonIds);
    }

    /// <summary>
    /// [WA-GOALS] My Goals button transitions to goal progress
    /// </summary>
    [Fact]
    public async Task WA_GOALS_Button_transitions_to_goal_progress()
    {
        _fixture.ClearCapturedMessages();

        // Send "my_goals" button reply -- this triggers goal-progress flow
        var response = await _client.PostAsync("/webhook",
            WebhookPayloads.ButtonReply(Phone, "my_goals", "My Goals"));

        Assert.True(response.IsSuccessStatusCode);

        // The main menu returns NextFlowId: "goal-progress", which chains into
        // GoalProgressFlow and lists goals as a list message.
        Assert.Single(_fixture.MessageHandler.CapturedRequests);
        var payload = _fixture.MessageHandler.GetPayloads()[0];

        var interactiveType = payload.GetProperty("interactive").GetProperty("type").GetString();
        Assert.Equal("list", interactiveType);

        // Session should now be in goal-progress flow
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var session = await db.ConversationSessions
            .FirstOrDefaultAsync(s => s.PhoneNumber == "+" + Phone && s.Status == SessionStatus.Active);
        Assert.NotNull(session);
        Assert.Equal("goal-progress", session.CurrentFlowId);
    }
}
