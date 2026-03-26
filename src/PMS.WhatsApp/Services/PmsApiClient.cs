using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using PMS.Domain.Enums;

namespace PMS.WhatsApp.Services;

public class PmsApiClient
{
    private readonly HttpClient _http;
    private readonly ILogger<PmsApiClient> _logger;

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public PmsApiClient(HttpClient http, ILogger<PmsApiClient> logger)
    {
        _http = http;
        _logger = logger;
    }

    // Protected parameterless constructor for test substitution
    protected PmsApiClient() : this(null!, null!)
    {
    }

    // Auth endpoints (no JWT required -- AllowAnonymous)

    public virtual async Task<WhatsAppLookupResult?> LookupByPhoneAsync(string phone, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/v1/auth/whatsapp/lookup", new { PhoneNumber = phone }, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("WhatsApp lookup failed for phone {Phone}, status={Status}", phone, (int)response.StatusCode);
            return null;
        }
        return await response.Content.ReadFromJsonAsync<WhatsAppLookupResult>(_jsonOptions, ct);
    }

    public virtual async Task<PinSetupResult> SetupPinAsync(Guid employeeId, string pin, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/v1/auth/whatsapp/pin-setup", new { EmployeeId = employeeId, Pin = pin }, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("PIN setup API call failed, status={Status}", (int)response.StatusCode);
            return new PinSetupResult(false, "Failed to set up PIN. Please try again.");
        }
        return await response.Content.ReadFromJsonAsync<PinSetupResult>(_jsonOptions, ct) ?? new(false, "Failed");
    }

    public virtual async Task<PinVerifyResult> VerifyPinAsync(Guid employeeId, string pin, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/v1/auth/whatsapp/pin-verify", new { EmployeeId = employeeId, Pin = pin }, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("PIN verify API call failed, status={Status}", (int)response.StatusCode);
            return new PinVerifyResult(false, null, "Failed to verify PIN. Please try again.");
        }
        return await response.Content.ReadFromJsonAsync<PinVerifyResult>(_jsonOptions, ct) ?? new(false, null, "Failed");
    }

    public virtual async Task<string?> LoginAsync(string email, CancellationToken ct)
    {
        var response = await _http.PostAsJsonAsync("/api/v1/auth/login", new { email }, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Login failed for email {Email}, status={Status}", email, (int)response.StatusCode);
            return null;
        }
        var result = await response.Content.ReadFromJsonAsync<JsonElement>(_jsonOptions, ct);
        return result.TryGetProperty("token", out var tokenProp) ? tokenProp.GetString() : null;
    }

    // Goal endpoints (require JWT)

    public virtual async Task<List<GoalListItem>> ListGoalsAsync(string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/goals");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("ListGoals API call failed, status={Status}", (int)response.StatusCode);
            return [];
        }
        return await response.Content.ReadFromJsonAsync<List<GoalListItem>>(_jsonOptions, ct) ?? [];
    }

    public virtual async Task<GoalDetail?> GetGoalAsync(string token, Guid goalId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/goals/{goalId}");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("GetGoal API call failed for {GoalId}, status={Status}", goalId, (int)response.StatusCode);
            return null;
        }
        return await response.Content.ReadFromJsonAsync<GoalDetail>(_jsonOptions, ct);
    }

    public virtual async Task<bool> UpdateGoalProgressAsync(string token, Guid goalId, GoalProgressUpdate progressData, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/goals/{goalId}/progress");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(progressData);
        var response = await _http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("UpdateGoalProgress API call failed for {GoalId}, status={Status}", goalId, (int)response.StatusCode);
        }
        return response.IsSuccessStatusCode;
    }
}

// DTOs for PmsApiClient responses -- match the API's actual response shapes

public record WhatsAppLookupResult(Guid Id, string Email, string FullName, bool HasPinSetup, bool IsPinLocked);
public record PinSetupResult(bool Success, string Message);
public record PinVerifyResult(bool Success, string? Token, string Message);

// Matches GoalDto from PMS.Application.Goals.DTOs
public record GoalListItem(
    Guid Id,
    string Title,
    GoalStatus Status,
    GoalType Type,
    int Progress,
    DateTime? DueDate,
    Guid EmployeeId,
    string EmployeeName,
    int KeyResultCount
);

// Matches GoalDetailDto from PMS.Application.Goals.DTOs
public record GoalDetail(
    Guid Id,
    string Title,
    string? Description,
    GoalStatus Status,
    GoalType Type,
    int Weight,
    int Progress,
    DateTime? DueDate,
    Guid EmployeeId,
    string EmployeeName,
    List<KeyResultItem> KeyResults,
    Guid? ParentGoalId = null,
    string? ParentGoalTitle = null
);

// Matches KeyResultDto from PMS.Application.Goals.DTOs
public record KeyResultItem(
    Guid Id,
    string Title,
    KeyResultUnit Unit,
    KeyResultStatus Status,
    decimal TargetValue,
    decimal CurrentValue,
    int ProgressPercentage
);

// For updating goal progress via API
public record GoalProgressUpdate
{
    public int? ManualProgress { get; init; }
    public List<KeyResultProgressUpdateDto>? KeyResultUpdates { get; init; }
}

public record KeyResultProgressUpdateDto(Guid KeyResultId, decimal CurrentValue);
