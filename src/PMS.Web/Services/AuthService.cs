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

    // Cached parsed claims -- lazily populated on first access after token is set
    private JsonElement? _parsedPayload;
    private bool _payloadParsed;

    // Active role switching -- null means all roles active (default)
    private string? _activeRole;
    private bool _activeRoleLoaded;

    public string? ActiveRole => _activeRole;

    public AuthService(IJSRuntime js) => _js = js;

    /// <summary>
    /// Loads the active role from sessionStorage. Call once after first render.
    /// </summary>
    public async Task LoadActiveRoleAsync()
    {
        if (_activeRoleLoaded) return;
        _activeRoleLoaded = true;
        _activeRole = await _js.InvokeAsync<string?>("sessionStorage.getItem", "pms_active_role");
    }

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
    /// Returns all individual role names from the JWT as an array.
    /// E.g., ["Employee", "Manager", "HRAdmin"] for a user with those flags set.
    /// </summary>
    public string[] GetAllRoles()
    {
        var role = GetRoleFromToken();
        var names = new List<string>();
        if (role.HasFlag(UserRole.Employee))       names.Add("Employee");
        if (role.HasFlag(UserRole.Manager))        names.Add("Manager");
        if (role.HasFlag(UserRole.DepartmentHead)) names.Add("DepartmentHead");
        if (role.HasFlag(UserRole.HRAdmin))        names.Add("HRAdmin");
        if (role.HasFlag(UserRole.Executive))      names.Add("Executive");
        return names.ToArray();
    }

    /// <summary>
    /// Sets the active role for UI filtering. Pass null to deactivate filtering (all roles active).
    /// When a single role is active, IsHrAdmin/IsManager/HasRole only return true for that role.
    /// Persisted in sessionStorage so it survives page navigations.
    /// </summary>
    public async Task SetActiveRoleAsync(string? role)
    {
        _activeRole = role;
        if (role is not null)
            await _js.InvokeVoidAsync("sessionStorage.setItem", "pms_active_role", role);
        else
            await _js.InvokeVoidAsync("sessionStorage.removeItem", "pms_active_role");
    }

    /// <summary>
    /// Returns true if the current user has the HRAdmin role flag,
    /// respecting active role switching.
    /// </summary>
    public bool IsHrAdmin()
    {
        if (_activeRole is not null)
            return string.Equals(_activeRole, "HRAdmin", StringComparison.OrdinalIgnoreCase);
        return GetRoleFromToken().HasFlag(UserRole.HRAdmin);
    }

    /// <summary>
    /// Returns true if the current user has any management-level role
    /// (Manager, DepartmentHead, HRAdmin, or Executive), respecting active role switching.
    /// </summary>
    public bool IsManager()
    {
        if (_activeRole is not null)
        {
            return string.Equals(_activeRole, "Manager", StringComparison.OrdinalIgnoreCase)
                || string.Equals(_activeRole, "DepartmentHead", StringComparison.OrdinalIgnoreCase)
                || string.Equals(_activeRole, "HRAdmin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(_activeRole, "Executive", StringComparison.OrdinalIgnoreCase);
        }
        var role = GetRoleFromToken();
        return role.HasFlag(UserRole.Manager)
            || role.HasFlag(UserRole.DepartmentHead)
            || role.HasFlag(UserRole.HRAdmin)
            || role.HasFlag(UserRole.Executive);
    }

    /// <summary>
    /// Returns true if the current user's role flags include the named role,
    /// respecting active role switching.
    /// Accepts role names like "HRAdmin", "Manager", "DepartmentHead", "Executive", "Employee".
    /// </summary>
    public bool HasRole(string roleName)
    {
        if (_activeRole is not null)
            return string.Equals(_activeRole, roleName, StringComparison.OrdinalIgnoreCase);
        if (Enum.TryParse<UserRole>(roleName, ignoreCase: true, out var parsed))
            return GetRoleFromToken().HasFlag(parsed);
        return false;
    }

    // ── Internal helpers ──

    private void ClearCachedClaims()
    {
        _parsedPayload = null;
        _payloadParsed = false;
        _activeRole = null;
        _activeRoleLoaded = false;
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
