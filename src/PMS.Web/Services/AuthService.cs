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

    // Cached parsed claims — lazily populated on first access after token is set
    private JsonElement? _parsedPayload;
    private bool _payloadParsed;

    public AuthService(IJSRuntime js) => _js = js;

    public async Task<string?> GetTokenAsync()
    {
        _token ??= await _js.InvokeAsync<string?>("localStorage.getItem", "pms_token");
        return _token;
    }

    public async Task SetTokenAsync(string token)
    {
        _token = token;
        ClearCachedClaims();
        await _js.InvokeVoidAsync("localStorage.setItem", "pms_token", token);
    }

    public async Task LogoutAsync()
    {
        _token = null;
        ClearCachedClaims();
        await _js.InvokeVoidAsync("localStorage.removeItem", "pms_token");
    }

    public bool IsAuthenticated => _token is not null;

    // ── Claim accessors (sync, cached after first parse) ──

    /// <summary>
    /// Extracts the role flags from the current JWT token.
    /// Returns <see cref="UserRole.Employee"/> as fallback if the claim is missing or unparseable.
    /// </summary>
    public UserRole GetRoleFromToken()
    {
        var payload = GetPayload();
        if (payload is null) return UserRole.Employee;

        if (payload.Value.TryGetProperty("role_flags", out var roleProp)
            && int.TryParse(roleProp.GetString(), out var flags))
        {
            return (UserRole)flags;
        }

        return UserRole.Employee;
    }

    /// <summary>
    /// Gets the current employee's ID from the JWT "nameidentifier" claim.
    /// Returns null if no token or claim is missing.
    /// </summary>
    public Guid? GetCurrentEmployeeId()
    {
        var payload = GetPayload();
        if (payload is null) return null;

        // Standard ClaimTypes.NameIdentifier serializes as the full URI
        if (payload.Value.TryGetProperty("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier", out var idProp))
        {
            var idStr = idProp.GetString();
            if (idStr is not null && Guid.TryParse(idStr, out var id))
                return id;
        }

        // Fallback: check "sub" claim
        if (payload.Value.TryGetProperty("sub", out var subProp))
        {
            var subStr = subProp.GetString();
            if (subStr is not null && Guid.TryParse(subStr, out var id))
                return id;
        }

        return null;
    }

    /// <summary>
    /// Gets the current user's email from the JWT claims.
    /// </summary>
    public string? GetCurrentEmail()
    {
        var payload = GetPayload();
        if (payload is null) return null;

        if (payload.Value.TryGetProperty("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress", out var emailProp))
            return emailProp.GetString();

        return null;
    }

    /// <summary>
    /// Returns true if the current user has the HRAdmin role flag.
    /// </summary>
    public bool IsHrAdmin() => GetRoleFromToken().HasFlag(UserRole.HRAdmin);

    /// <summary>
    /// Returns true if the current user has any management-level role
    /// (Manager, DepartmentHead, HRAdmin, or Executive).
    /// </summary>
    public bool IsManager()
    {
        var role = GetRoleFromToken();
        return role.HasFlag(UserRole.Manager)
            || role.HasFlag(UserRole.DepartmentHead)
            || role.HasFlag(UserRole.HRAdmin)
            || role.HasFlag(UserRole.Executive);
    }

    /// <summary>
    /// Returns true if the current user's role flags include the named role.
    /// Accepts role names like "HRAdmin", "Manager", "DepartmentHead", "Executive", "Employee".
    /// </summary>
    public bool HasRole(string roleName)
    {
        if (Enum.TryParse<UserRole>(roleName, ignoreCase: true, out var parsed))
            return GetRoleFromToken().HasFlag(parsed);
        return false;
    }

    // ── Internal helpers ──

    private void ClearCachedClaims()
    {
        _parsedPayload = null;
        _payloadParsed = false;
    }

    private JsonElement? GetPayload()
    {
        if (_payloadParsed) return _parsedPayload;
        _payloadParsed = true;

        if (_token is null) return null;

        try
        {
            var segments = _token.Split('.');
            if (segments.Length < 2) return null;
            var payload = segments[1];
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));
            var doc = JsonDocument.Parse(json);
            _parsedPayload = doc.RootElement.Clone();
            return _parsedPayload;
        }
        catch
        {
            return null;
        }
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
