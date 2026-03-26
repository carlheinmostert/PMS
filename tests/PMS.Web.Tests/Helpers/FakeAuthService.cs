using System.Text;
using System.Text.Json;
using PMS.Web.Models;

namespace PMS.Web.Tests.Helpers;

/// <summary>
/// In-memory replacement for <see cref="PMS.Web.Services.AuthService"/>
/// that avoids IJSRuntime calls (localStorage/sessionStorage).
/// </summary>
public class FakeAuthService
{
    private string? _token;
    private JsonElement? _parsedPayload;
    private bool _payloadParsed;
    private string? _activeRole;

    public string? ActiveRole => _activeRole;
    public bool IsAuthenticated => _token is not null;

    // ── Token management (in-memory, no JS interop) ──

    public Task<string?> GetTokenAsync()
    {
        return Task.FromResult(_token);
    }

    public Task SetTokenAsync(string token)
    {
        _token = token;
        ClearCachedClaims();
        return Task.CompletedTask;
    }

    public Task LogoutAsync()
    {
        _token = null;
        ClearCachedClaims();
        return Task.CompletedTask;
    }

    // ── Active role (in-memory, no sessionStorage) ──

    public Task LoadActiveRoleAsync()
    {
        // No-op: in-memory state is always "loaded"
        return Task.CompletedTask;
    }

    public Task SetActiveRoleAsync(string? role)
    {
        _activeRole = role;
        return Task.CompletedTask;
    }

    // ── Claim accessors (same logic as AuthService) ──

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

    public Guid? GetCurrentEmployeeId()
    {
        var payload = GetPayload();
        if (payload is null) return null;

        if (payload.Value.TryGetProperty("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier", out var idProp))
        {
            var idStr = idProp.GetString();
            if (idStr is not null && Guid.TryParse(idStr, out var id))
                return id;
        }

        if (payload.Value.TryGetProperty("sub", out var subProp))
        {
            var subStr = subProp.GetString();
            if (subStr is not null && Guid.TryParse(subStr, out var id))
                return id;
        }

        return null;
    }

    public string? GetCurrentEmail()
    {
        var payload = GetPayload();
        if (payload is null) return null;

        if (payload.Value.TryGetProperty("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress", out var emailProp))
            return emailProp.GetString();

        return null;
    }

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

    public bool IsHrAdmin()
    {
        if (_activeRole is not null)
            return string.Equals(_activeRole, "HRAdmin", StringComparison.OrdinalIgnoreCase);
        return GetRoleFromToken().HasFlag(UserRole.HRAdmin);
    }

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

    public bool HasRole(string roleName)
    {
        if (_activeRole is not null)
            return string.Equals(_activeRole, roleName, StringComparison.OrdinalIgnoreCase);
        if (Enum.TryParse<UserRole>(roleName, ignoreCase: true, out var parsed))
            return GetRoleFromToken().HasFlag(parsed);
        return false;
    }

    // ── Helpers ──

    private void ClearCachedClaims()
    {
        _parsedPayload = null;
        _payloadParsed = false;
        _activeRole = null;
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
