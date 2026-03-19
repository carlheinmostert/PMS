using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.JSInterop;
using PMS.Web.Models;

namespace PMS.Web.Services;

public class AuthService
{
    private readonly IJSRuntime _js;
    private string? _token;

    public AuthService(IJSRuntime js) => _js = js;

    public async Task<string?> GetTokenAsync()
    {
        _token ??= await _js.InvokeAsync<string?>("localStorage.getItem", "pms_token");
        return _token;
    }

    public async Task SetTokenAsync(string token)
    {
        _token = token;
        await _js.InvokeVoidAsync("localStorage.setItem", "pms_token", token);
    }

    public async Task LogoutAsync()
    {
        _token = null;
        await _js.InvokeVoidAsync("localStorage.removeItem", "pms_token");
    }

    public bool IsAuthenticated => _token is not null;

    /// <summary>
    /// Extracts the role flags from the current JWT token.
    /// Returns <see cref="UserRole.Employee"/> as fallback if the claim is missing or unparseable.
    /// </summary>
    public UserRole GetRoleFromToken()
    {
        if (_token is null) return UserRole.Employee;

        try
        {
            var payload = _token.Split('.')[1];
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("role_flags", out var roleProp)
                && int.TryParse(roleProp.GetString(), out var flags))
            {
                return (UserRole)flags;
            }
        }
        catch
        {
            // Token decode failure — fall back to Employee
        }

        return UserRole.Employee;
    }
}

public class AuthDelegatingHandler : DelegatingHandler
{
    private readonly AuthService _authService;

    public AuthDelegatingHandler(AuthService authService) => _authService = authService;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _authService.GetTokenAsync();
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }
}
