using System.Text.Json;
using Microsoft.Extensions.Logging;
using PMS.WhatsApp.Conversations;

namespace PMS.WhatsApp.Services;

public class WhatsAppApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _phoneNumberId;
    private readonly string _accessToken;
    private readonly ILogger<WhatsAppApiClient> _logger;

    public WhatsAppApiClient(HttpClient httpClient, IConfiguration config, ILogger<WhatsAppApiClient> logger)
    {
        _httpClient = httpClient;
        _phoneNumberId = config["WhatsApp:PhoneNumberId"] ?? "";
        _accessToken = config["WhatsApp:AccessToken"] ?? "";
        _logger = logger;
    }

    public async Task SendTextMessageAsync(string to, string text, CancellationToken ct)
    {
        var payload = new
        {
            messaging_product = "whatsapp",
            to,
            type = "text",
            text = new { body = text }
        };

        await SendPayloadAsync(payload, ct);
    }

    public async Task SendButtonMessageAsync(string to, string bodyText, List<ButtonOption> buttons, CancellationToken ct)
    {
        var payload = new
        {
            messaging_product = "whatsapp",
            to,
            type = "interactive",
            interactive = new
            {
                type = "button",
                body = new { text = bodyText },
                action = new
                {
                    buttons = buttons.Select(b => new
                    {
                        type = "reply",
                        reply = new { id = b.Id, title = b.Title }
                    }).ToArray()
                }
            }
        };

        await SendPayloadAsync(payload, ct);
    }

    public async Task SendListMessageAsync(string to, string bodyText, string buttonLabel, List<ListSection> sections, CancellationToken ct)
    {
        var payload = new
        {
            messaging_product = "whatsapp",
            to,
            type = "interactive",
            interactive = new
            {
                type = "list",
                body = new { text = bodyText },
                action = new
                {
                    button = buttonLabel,
                    sections = sections.Select(s => new
                    {
                        title = s.Title,
                        rows = s.Rows.Select(r => new
                        {
                            id = r.Id,
                            title = r.Title,
                            description = r.Description
                        }).ToArray()
                    }).ToArray()
                }
            }
        };

        await SendPayloadAsync(payload, ct);
    }

    private async Task SendPayloadAsync(object payload, CancellationToken ct)
    {
        var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://graph.facebook.com/v18.0/{_phoneNumberId}/messages")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _accessToken);

        var response = await _httpClient.SendAsync(request, ct);

        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation("Outbound message sent to WhatsApp API, status={StatusCode}", (int)response.StatusCode);
        }
        else
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("WhatsApp API error: status={StatusCode}, body={Body}", (int)response.StatusCode, body);
        }
    }
}
