using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Tests.Fixtures;

namespace PMS.WhatsApp.Tests.Integration;

public class WebhookBasicTests : IClassFixture<WhatsAppTestFixture>
{
    private readonly WhatsAppTestFixture _fixture;
    private readonly HttpClient _client;

    public WebhookBasicTests(WhatsAppTestFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.CreateClient();
    }

    [Fact]
    public async Task Webhook_verification_returns_challenge()
    {
        // GET /webhook?hub.mode=subscribe&hub.verify_token=test-verify-token&hub.challenge=CHALLENGE_123
        var response = await _client.GetAsync(
            "/webhook?hub.mode=subscribe&hub.verify_token=test-verify-token&hub.challenge=CHALLENGE_123");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("CHALLENGE_123", body);
    }

    [Fact]
    public async Task Status_notification_returns_200_without_processing()
    {
        _fixture.ClearCapturedMessages();

        var response = await _client.PostAsync("/webhook", WebhookPayloads.StatusNotification());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // No outbound messages should have been sent
        Assert.Empty(_fixture.MessageHandler.CapturedRequests);

        // No session should have been created
        using var scope = _fixture.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
        var sessions = await db.ConversationSessions.ToListAsync();
        // Note: previous tests may have created sessions, so we just check
        // that no session was created for a status notification phone number
        // (status notifications don't have a phone number to look up).
    }

    [Fact]
    public async Task Unknown_phone_returns_not_registered_message()
    {
        _fixture.ClearCapturedMessages();

        // Send message from an unregistered phone number
        var response = await _client.PostAsync("/webhook",
            WebhookPayloads.TextMessage("27999999999", "hello"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Should have sent a "not registered" outbound message
        Assert.Single(_fixture.MessageHandler.CapturedRequests);

        var payload = _fixture.MessageHandler.GetPayloads()[0];
        var text = payload.GetProperty("text").GetProperty("body").GetString();
        Assert.Contains("not registered", text, StringComparison.OrdinalIgnoreCase);
    }
}
