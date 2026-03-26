using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PMS.Domain.Entities;
using PMS.Domain.Enums;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Auth;
using PMS.Infrastructure.Persistence;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[AllowAnonymous]
public class AuthController : ControllerBase
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IJwtTokenService _jwtService;
    private readonly PinAuthService _pinAuth;
    private readonly IConfiguration _config;
    private readonly PmsDbContext _db;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IRepository<Employee> empRepo,
        IJwtTokenService jwtService,
        PinAuthService pinAuth,
        IConfiguration config,
        PmsDbContext db,
        ILogger<AuthController> logger)
    {
        _empRepo = empRepo;
        _jwtService = jwtService;
        _pinAuth = pinAuth;
        _config = config;
        _db = db;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var employees = await _empRepo.FindAsync(e => e.Email == request.Email, ct);
        var employee = employees.FirstOrDefault();
        if (employee is null)
        {
            _logger.LogWarning("Login failed for email {Email}", request.Email);
            return Unauthorized(new { error = "Invalid credentials" });
        }

        var token = _jwtService.GenerateToken(employee);
        _logger.LogInformation("Login success for employee {EmployeeId}, email={Email}", employee.Id, employee.Email);
        return Ok(new { token, employee = new { employee.Id, employee.FullName, employee.Email, employee.Role } });
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsersForLogin([FromQuery] string? search, CancellationToken ct)
    {
        if (!string.Equals(_config["DevFeatures:QuickLogin"], "true", StringComparison.OrdinalIgnoreCase))
            return NotFound();

        var query = _db.Employees.AsQueryable();

        if (!string.IsNullOrEmpty(search) && search.Length >= 2)
        {
            var lower = search.ToLower();
            query = query.Where(e =>
                (e.FirstName + " " + e.LastName).ToLower().Contains(lower) ||
                e.Email.ToLower().Contains(lower));
        }

        var employees = (await query
            .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
            .Take(20)
            .Select(e => new
            {
                e.Id,
                FullName = e.FirstName + " " + e.LastName,
                e.Email,
                e.Role
            })
            .ToListAsync(ct))
            .Select(e => new
            {
                e.Id,
                e.FullName,
                e.Email,
                Role = FormatRole(e.Role)
            });

        return Ok(employees);
    }

    [HttpPost("whatsapp/lookup")]
    public async Task<IActionResult> WhatsAppLookup([FromBody] WhatsAppLookupRequest request, CancellationToken ct)
    {
        var employee = await _pinAuth.FindEmployeeByPhoneAsync(request.PhoneNumber, ct);
        if (employee is null)
        {
            _logger.LogWarning("WhatsApp lookup failed for phone {Phone}", request.PhoneNumber);
            return NotFound();
        }

        return Ok(new WhatsAppLookupResponse(employee.Id, employee.Email, employee.FullName, employee.HasPinSetup, employee.IsPinLocked));
    }

    [HttpPost("whatsapp/pin-setup")]
    public async Task<IActionResult> WhatsAppPinSetup([FromBody] PinSetupRequest request, CancellationToken ct)
    {
        var (success, message) = await _pinAuth.SetupPinAsync(request.EmployeeId, request.Pin, ct);
        return Ok(new PinSetupResponse(success, message));
    }

    [HttpPost("whatsapp/pin-verify")]
    public async Task<IActionResult> WhatsAppPinVerify([FromBody] PinVerifyRequest request, CancellationToken ct)
    {
        var (success, message) = await _pinAuth.VerifyPinAsync(request.EmployeeId, request.Pin, ct);

        string? token = null;
        if (success)
        {
            var employee = await _db.Employees.FindAsync([request.EmployeeId], ct);
            if (employee is not null)
            {
                token = _jwtService.GenerateToken(employee);
                _logger.LogInformation("WhatsApp PIN verified, JWT issued for employee {EmployeeId}", request.EmployeeId);
            }
        }

        return Ok(new PinVerifyResponse(success, token, message));
    }

    private static string FormatRole(Role role)
    {
        var names = new List<string>();
        if (role.HasFlag(Role.Employee)) names.Add("Employee");
        if (role.HasFlag(Role.Manager)) names.Add("Manager");
        if (role.HasFlag(Role.DepartmentHead)) names.Add("DeptHead");
        if (role.HasFlag(Role.HRAdmin)) names.Add("HRAdmin");
        if (role.HasFlag(Role.Executive)) names.Add("Executive");
        return names.Count > 0 ? string.Join(", ", names) : "Employee";
    }
}

public record LoginRequest(string Email);
public record WhatsAppLookupRequest(string PhoneNumber);
public record WhatsAppLookupResponse(Guid Id, string Email, string FullName, bool HasPinSetup, bool IsPinLocked);
public record PinSetupRequest(Guid EmployeeId, string Pin);
public record PinSetupResponse(bool Success, string Message);
public record PinVerifyRequest(Guid EmployeeId, string Pin);
public record PinVerifyResponse(bool Success, string? Token, string Message);
