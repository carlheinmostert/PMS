namespace PMS.Web.Models;

/// <summary>
/// Client-side mirror of PMS.Domain.Enums.Role.
/// Kept in sync manually — values must match the server enum.
/// </summary>
[Flags]
public enum UserRole
{
    Employee       = 1,
    Manager        = 2,
    DepartmentHead = 4,
    HRAdmin        = 8,
    Executive      = 16
}
