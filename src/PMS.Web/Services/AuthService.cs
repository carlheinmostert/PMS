using System.Net.Http.Headers;
using Microsoft.JSInterop;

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
