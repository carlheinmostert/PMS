using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using PMS.Application.Common;
using PMS.Domain.Enums;

namespace PMS.Infrastructure.Services;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public Guid EmployeeId
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user is null) return Guid.Empty;

            // Try standard ClaimTypes.NameIdentifier (long URI), then "sub", then short form
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? user.FindFirstValue("sub")
                  ?? user.FindFirstValue("nameidentifier");

            return id is not null && Guid.TryParse(id, out var parsed) ? parsed : Guid.Empty;
        }
    }

    public Role Role
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user is null) return Role.Employee;

            var flags = user.FindFirstValue("role_flags")
                     ?? user.FindFirstValue("role");

            return flags is not null && int.TryParse(flags, out var parsed) ? (Role)parsed : Role.Employee;
        }
    }

    public bool IsInRole(Role role) => Role.HasFlag(role);
}
