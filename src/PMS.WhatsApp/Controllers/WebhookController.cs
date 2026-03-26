using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Services;
using System.Security.Cryptography;
using System.Text;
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
    private readonly IConfiguration _config;
    private readonly IDataProtector _protector;

    private const string DataProtectionPurpose = "PMS.WhatsApp.AuthToken";

    public WebhookController(
        ConversationEngine engine,
        WhatsAppApiClient apiClient,
        PmsApiClient pmsApi,
        PmsDbContext db,
        ILogger<WebhookController> logger,
        IConfiguration config,
        IDataProtectionProvider dataProtectionProvider)
    {
        _engine = engine;
        _apiClient = apiClient;
        _pmsApi = pmsApi;
        _db = db;
        _logger = logger;
        _config = config;
        _protector = dataProtectionProvider.CreateProtector(DataProtectionPurpose);
    }

    [HttpGet]
    public IActionResult Verify([FromQuery(Name = "hub.mode")] string mode,
        [FromQuery(Name = "hub.verify_token")] string token,
        [FromQuery(Name = "hub.challenge")] string challenge)
    {
        var expectedToken = _config["WhatsApp:VerifyToken"];
        if (mode == "subscribe" && token == expectedToken)
        {
            _logger.LogInformation("Webhook verification succeeded");
            return Ok(challenge);
        }

        _logger.LogWarning("Webhook verification failed: mode={Mode}, token mismatch={Mismatch}",
            mode, token != expectedToken);
        return Forbid();
    }

    [HttpPost]
    public async Task<IActionResult> Receive([FromBody] JsonElement payload, CancellationToken ct)
    {
        // C3: HMAC signature validation
        var appSecret = _config["WhatsApp:AppSecret"];
        if (!string.IsNullOrEmpty(appSecret))
        {
            var signature = Request.Headers["X-Hub-Signature-256"].FirstOrDefault();
            if (string.IsNullOrEmpty(signature))
            {
                _logger.LogWarning("Webhook POST rejected: missing X-Hub-Signature-256 header");
                return StatusCode(403, "Missing signature");
            }

            var payloadBytes = Encoding.UTF8.GetBytes(payload.GetRawText());
            var keyBytes = Encoding.UTF8.GetBytes(appSecret);
            using var hmac = new HMACSHA256(keyBytes);
            var hash = hmac.ComputeHash(payloadBytes);
            var expectedSignature = "sha256=" + Convert.ToHexStringLower(hash);

            if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(expectedSignature),
                Encoding.UTF8.GetBytes(signature)))
            {
                _logger.LogWarning("Webhook POST rejected: HMAC signature mismatch");
                return StatusCode(403, "Invalid signature");
            }

            _logger.LogDebug("HMAC signature validated successfully");
        }
        else
        {
            _logger.LogWarning("WhatsApp:AppSecret not configured -- skipping HMAC validation (dev mode)");
        }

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
                        session.AuthToken = ProtectToken(verifyResult.Token);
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
                var jwtToken = await _pmsApi.LoginAsync(lookup.Email, ct);
                if (jwtToken is not null)
                {
                    session.AuthToken = ProtectToken(jwtToken);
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
            var unprotectedToken = UnprotectToken(session.AuthToken);
            _logger.LogInformation("Routing to flow {FlowId} for employee {EmployeeId}", currentFlowId, lookup.Id);
            var currentFlowState = session.FlowState;
            var currentMessage = messageText;
            ConversationResponse response;
            var chainCount = 0;

            do
            {
                var context = new ConversationContext(lookup.Id, phoneNumber, currentFlowId, currentFlowState, unprotectedToken);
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

    /// <summary>
    /// Encrypts a token for storage at rest. Returns null if input is null.
    /// </summary>
    private string? ProtectToken(string? token)
    {
        if (string.IsNullOrEmpty(token))
            return token;

        return _protector.Protect(token);
    }

    /// <summary>
    /// Decrypts a token from storage. Handles migration period where tokens may be unencrypted.
    /// Returns null if input is null.
    /// </summary>
    private string? UnprotectToken(string? protectedToken)
    {
        if (string.IsNullOrEmpty(protectedToken))
            return protectedToken;

        try
        {
            return _protector.Unprotect(protectedToken);
        }
        catch (CryptographicException)
        {
            // Token is not encrypted (migration period) -- return as-is
            _logger.LogWarning("AuthToken found in unencrypted form -- will be re-encrypted on next save");
            return protectedToken;
        }
    }
}
