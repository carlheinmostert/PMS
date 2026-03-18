using Microsoft.AspNetCore.Mvc;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Services;
using System.Text.Json;

namespace PMS.WhatsApp.Controllers;

[ApiController]
[Route("webhook")]
public class WebhookController : ControllerBase
{
    private readonly ConversationEngine _engine;
    private readonly WhatsAppApiClient _apiClient;
    private readonly PinAuthService _pinAuth;

    public WebhookController(ConversationEngine engine, WhatsAppApiClient apiClient, PinAuthService pinAuth)
    {
        _engine = engine;
        _apiClient = apiClient;
        _pinAuth = pinAuth;
    }

    [HttpGet]
    public IActionResult Verify([FromQuery(Name = "hub.mode")] string mode,
        [FromQuery(Name = "hub.verify_token")] string token,
        [FromQuery(Name = "hub.challenge")] string challenge)
    {
        return mode == "subscribe" ? Ok(challenge) : Forbid();
    }

    [HttpPost]
    public async Task<IActionResult> Receive([FromBody] JsonElement payload, CancellationToken ct)
    {
        try
        {
            var entry = payload.GetProperty("entry")[0];
            var change = entry.GetProperty("changes")[0].GetProperty("value");
            var message = change.GetProperty("messages")[0];
            var from = message.GetProperty("from").GetString()!;
            var text = message.GetProperty("text").GetProperty("body").GetString()!;

            // TODO: Look up employee by phone, manage session state
            var context = new ConversationContext(Guid.Empty, from, null, null);
            var response = await _engine.ProcessAsync(context, text, ct);
            await _apiClient.SendTextMessageAsync(from, response.Message, ct);
        }
        catch
        {
            // Log and continue — WhatsApp expects 200 even on processing errors
        }

        return Ok();
    }
}
