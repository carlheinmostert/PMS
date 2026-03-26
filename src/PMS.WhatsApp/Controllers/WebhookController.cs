using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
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
    private readonly PmsApiClient _pmsApi;
    private readonly PmsDbContext _db;
    private readonly ILogger<WebhookController> _logger;

    public WebhookController(
        ConversationEngine engine,
        WhatsAppApiClient apiClient,
        PmsApiClient pmsApi,
        PmsDbContext db,
        ILogger<WebhookController> logger)
    {
        _engine = engine;
        _apiClient = apiClient;
        _pmsApi = pmsApi;
        _db = db;
        _logger = logger;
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
        string? phoneNumber = null;
        try
        {
            var entry = payload.GetProperty("entry")[0];
            var change = entry.GetProperty("changes")[0].GetProperty("value");

            // Skip status updates (delivery receipts) — only process messages
            if (!change.TryGetProperty("messages", out var messages) || messages.GetArrayLength() == 0)
                return Ok();

            var message = messages[0];
            var rawPhone = message.GetProperty("from").GetString()!;

            // Extract message text from different message types
            var messageType = message.GetProperty("type").GetString();
            string messageText;

            if (messageType == "interactive")
            {
                var interactive = message.GetProperty("interactive");
                var interactiveType = interactive.GetProperty("type").GetString();
                messageText = interactiveType switch
                {
                    "button_reply" => interactive.GetProperty("button_reply").GetProperty("id").GetString()!,
                    "list_reply" => interactive.GetProperty("list_reply").GetProperty("id").GetString()!,
                    _ => ""
                };
            }
            else
            {
                // Standard text message
                messageText = message.GetProperty("text").GetProperty("body").GetString()!;
            }

            // WhatsApp sends numbers without +, DB may store with +. Normalize to +E.164.
            phoneNumber = rawPhone.StartsWith("+") ? rawPhone : $"+{rawPhone}";

            _logger.LogInformation("Message received from {Phone}, type={Type}", phoneNumber, messageType);

            // 1. Look up employee by phone number via PMS API
            var lookup = await _pmsApi.LookupByPhoneAsync(phoneNumber, ct);
            if (lookup == null)
            {
                await _apiClient.SendTextMessageAsync(phoneNumber,
                    "Sorry, your phone number is not registered in the system. Please contact HR.", ct);
                return Ok();
            }

            // 2. Upsert ConversationSession (WhatsApp's own entity -- direct DB access is fine)
            var session = await _db.ConversationSessions
                .FirstOrDefaultAsync(s => s.PhoneNumber == phoneNumber && s.Status == SessionStatus.Active, ct);

            if (session == null)
            {
                session = new ConversationSession
                {
                    EmployeeId = lookup.Id,
                    PhoneNumber = phoneNumber,
                    Status = SessionStatus.Active
                };
                _db.ConversationSessions.Add(session);
            }
            else
            {
                session.RecordActivity();
            }

            // 3. Log every inbound message
            _db.MessageLogs.Add(new MessageLog
            {
                Direction = MessageDirection.Inbound,
                PhoneNumber = phoneNumber,
                MessageText = messageText,
                SessionId = session.Id
            });

            await _db.SaveChangesAsync(ct);

            // 4. PIN setup flow
            if (!lookup.HasPinSetup)
            {
                if (session.CurrentFlowId == "pin-setup")
                {
                    // User is replying with their chosen PIN
                    var pinResult = await _pmsApi.SetupPinAsync(lookup.Id, messageText.Trim(), ct);
                    if (pinResult.Success)
                    {
                        // After PIN setup, get a JWT for the session
                        var verifyResult = await _pmsApi.VerifyPinAsync(lookup.Id, messageText.Trim(), ct);
                        session.AuthToken = verifyResult.Token;
                        session.CurrentFlowId = null;
                        session.FlowState = null;
                        await _db.SaveChangesAsync(ct);
                        await _apiClient.SendButtonMessageAsync(phoneNumber,
                            pinResult.Message + "\n\nWelcome to PMS! What would you like to do?",
                            [
                                new ButtonOption("my_goals", "My Goals"),
                                new ButtonOption("my_reviews", "My Reviews"),
                                new ButtonOption("my_feedback", "Feedback")
                            ], ct);
                    }
                    else
                    {
                        await _apiClient.SendTextMessageAsync(phoneNumber, pinResult.Message, ct);
                    }
                    return Ok();
                }

                // First time -- prompt for PIN
                session.CurrentFlowId = "pin-setup";
                await _db.SaveChangesAsync(ct);
                await _apiClient.SendTextMessageAsync(phoneNumber,
                    "Welcome to PMS! For security, please create a 4-digit PIN that you'll use each time you log in. Reply with your 4-digit PIN:", ct);
                return Ok();
            }

            // 5. Ensure session has a JWT for API calls
            if (string.IsNullOrEmpty(session.AuthToken))
            {
                var token = await _pmsApi.LoginAsync(lookup.Email, ct);
                if (token is not null)
                {
                    session.AuthToken = token;
                    await _db.SaveChangesAsync(ct);
                    _logger.LogInformation("JWT acquired for employee {EmployeeId} via login", lookup.Id);
                }
                else
                {
                    _logger.LogWarning("Failed to acquire JWT for employee {EmployeeId}", lookup.Id);
                }
            }

            // 6. Route to conversation engine for flow handling
            // Loop: if a flow transitions to another flow (NextFlowId), execute it immediately
            var currentFlowId = session.CurrentFlowId;
            _logger.LogInformation("Routing to flow {FlowId} for employee {EmployeeId}", currentFlowId, lookup.Id);
            var currentFlowState = session.FlowState;
            var currentMessage = messageText;
            ConversationResponse response;
            var chainCount = 0;

            do
            {
                var context = new ConversationContext(lookup.Id, phoneNumber, currentFlowId, currentFlowState, session.AuthToken);
                response = await _engine.ProcessAsync(context, currentMessage, ct);

                if (response.NextFlowId is not null)
                {
                    session.CurrentFlowId = response.NextFlowId;
                    session.FlowState = response.FlowState;
                    currentFlowId = response.NextFlowId;
                    currentFlowState = response.FlowState;
                    currentMessage = "";
                }
                chainCount++;
                if (chainCount > 10) break;
            } while (response.NextFlowId is not null);

            // Persist final session state
            session.CurrentFlowId = currentFlowId;
            session.FlowState = response.FlowState;
            await _db.SaveChangesAsync(ct);

            // Send the final response using appropriate message type
            if (response.ListMessage is not null)
            {
                await _apiClient.SendListMessageAsync(phoneNumber, response.Message,
                    response.ListMessage.ButtonLabel, response.ListMessage.Sections, ct);
            }
            else if (response.Buttons is not null && response.Buttons.Count > 0)
            {
                await _apiClient.SendButtonMessageAsync(phoneNumber, response.Message, response.Buttons, ct);
            }
            else if (!string.IsNullOrEmpty(response.Message))
            {
                await _apiClient.SendTextMessageAsync(phoneNumber, response.Message, ct);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Webhook error processing message from {Phone}", phoneNumber ?? "unknown");
        }

        return Ok();
    }
}
