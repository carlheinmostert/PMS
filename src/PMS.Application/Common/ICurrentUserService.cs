using PMS.Domain.Enums;

namespace PMS.Application.Common;

public interface ICurrentUserService
{
    Guid EmployeeId { get; }
    Role Role { get; }
    bool IsInRole(Role role);
}
