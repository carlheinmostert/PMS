using System.Text.Json;

namespace PMS.WhatsApp.Services;

public class WhatsAppApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _phoneNumberId;
    private readonly string _accessToken;

    public WhatsAppApiClient(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _phoneNumberId = config["WhatsApp:PhoneNumberId"] ?? "";
        _accessToken = config["WhatsApp:AccessToken"] ?? "";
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

        var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://graph.facebook.com/v18.0/{_phoneNumberId}/messages")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _accessToken);

        await _httpClient.SendAsync(request, ct);
    }
}
