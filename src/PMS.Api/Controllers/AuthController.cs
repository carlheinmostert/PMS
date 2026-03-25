using Microsoft.AspNetCore.Mvc;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;
using PMS.Infrastructure.Auth;

namespace PMS.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IRepository<Employee> _empRepo;
    private readonly IJwtTokenService _jwtService;

    public AuthController(IRepository<Employee> empRepo, IJwtTokenService jwtService)
    {
        _empRepo = empRepo;
        _jwtService = jwtService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var employees = await _empRepo.FindAsync(e => e.Email == request.Email, ct);
        var employee = employees.FirstOrDefault();
        if (employee is null)
            return Unauthorized(new { error = "Invalid credentials" });

        var token = _jwtService.GenerateToken(employee);
        return Ok(new { token, employee = new { employee.Id, employee.FullName, employee.Email, employee.Role } });
    }
}

public record LoginRequest(string Email);
