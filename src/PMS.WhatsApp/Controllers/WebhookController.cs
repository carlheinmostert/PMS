using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
    private readonly PinAuthService _pinAuth;
    private readonly PmsDbContext _db;

    public WebhookController(
        ConversationEngine engine,
        WhatsAppApiClient apiClient,
        PinAuthService pinAuth,
        PmsDbContext db)
    {
        _engine = engine;
        _apiClient = apiClient;
        _pinAuth = pinAuth;
        _db = db;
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
            var phoneNumber = message.GetProperty("from").GetString()!;
            var messageText = message.GetProperty("text").GetProperty("body").GetString()!;

            // 1. Look up employee by phone number
            var employee = await _pinAuth.FindEmployeeByPhoneAsync(phoneNumber, ct);
            if (employee == null)
            {
                await _apiClient.SendTextMessageAsync(phoneNumber,
                    "Sorry, your phone number is not registered in the system. Please contact HR.", ct);
                return Ok();
            }

            // 2. Upsert ConversationSession
            var session = await _db.ConversationSessions
                .FirstOrDefaultAsync(s => s.PhoneNumber == phoneNumber && s.Status == SessionStatus.Active, ct);

            if (session == null)
            {
                session = new ConversationSession
                {
                    EmployeeId = employee.Id,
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

            // 4. PIN setup check for first-time users
            if (!employee.HasPinSetup)
            {
                session.CurrentFlowId = "pin-setup";
                await _db.SaveChangesAsync(ct);
                await _apiClient.SendTextMessageAsync(phoneNumber,
                    "Welcome! For security, please set up a 4-digit PIN. Reply with your chosen PIN:", ct);
                return Ok();
            }

            // 5. Route to conversation engine for flow handling
            var context = new ConversationContext(employee.Id, phoneNumber, session.CurrentFlowId, session.FlowState);
            var response = await _engine.ProcessAsync(context, messageText, ct);
            await _apiClient.SendTextMessageAsync(phoneNumber, response.Message, ct);
        }
        catch
        {
            // Log and continue — WhatsApp expects 200 even on processing errors
        }

        return Ok();
    }
}
