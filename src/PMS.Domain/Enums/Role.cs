namespace PMS.Domain.Enums;

[Flags]
public enum Role
{
    Employee       = 1,
    Manager        = 2,
    DepartmentHead = 4,
    HRAdmin        = 8,
    Executive      = 16
}
