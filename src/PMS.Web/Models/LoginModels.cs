namespace PMS.Web.Models;

public class LoginResponse
{
    public string Token { get; set; } = "";
    public EmployeeInfo Employee { get; set; } = new();
}

public class EmployeeInfo
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
}
