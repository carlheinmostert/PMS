using System.Security.Cryptography;
using PMS.Domain.Entities;
using PMS.Domain.Interfaces;

namespace PMS.WhatsApp.Services;

public class PinAuthService
{
    private readonly IRepository<Employee> _empRepo;

    public PinAuthService(IRepository<Employee> empRepo)
    {
        _empRepo = empRepo;
    }

    public async Task<Employee?> AuthenticateAsync(string phoneNumber, string pin, CancellationToken ct)
    {
        var employees = await _empRepo.FindAsync(e => e.PhoneNumber == phoneNumber, ct);
        var employee = employees.FirstOrDefault();
        if (employee?.WhatsAppPinHash is null) return null;

        return VerifyPin(pin, employee.WhatsAppPinHash) ? employee : null;
    }

    public static string HashPin(string pin)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool VerifyPin(string pin, string storedHash)
    {
        var parts = storedHash.Split('.');
        if (parts.Length != 2) return false;
        var salt = Convert.FromBase64String(parts[0]);
        var expectedHash = Convert.FromBase64String(parts[1]);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
