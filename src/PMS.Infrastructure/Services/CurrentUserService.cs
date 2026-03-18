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
            var id = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            return id is not null ? Guid.Parse(id) : Guid.Empty;
        }
    }

    public Role Role
    {
        get
        {
            var flags = _httpContextAccessor.HttpContext?.User.FindFirstValue("role_flags");
            return flags is not null ? (Role)int.Parse(flags) : Role.Employee;
        }
    }

    public bool IsInRole(Role role) => Role.HasFlag(role);
}
