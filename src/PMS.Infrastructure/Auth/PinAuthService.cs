using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PMS.Domain.Entities;
using PMS.Infrastructure.Persistence;

namespace PMS.Infrastructure.Auth;

public class PinAuthService
{
    private readonly PmsDbContext _db;
    private readonly ILogger<PinAuthService> _logger;

    public PinAuthService(PmsDbContext db, ILogger<PinAuthService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<Employee?> FindEmployeeByPhoneAsync(string phoneNumber, CancellationToken ct)
    {
        return await _db.Set<Employee>()
            .FirstOrDefaultAsync(e => e.PhoneNumber == phoneNumber && !e.IsDeleted, ct);
    }

    public string HashPin(string pin)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPin(string pin, string pinHash)
    {
        var parts = pinHash.Split(':');
        if (parts.Length != 2) return false;

        byte[] salt = Convert.FromBase64String(parts[0]);
        byte[] expectedHash = Convert.FromBase64String(parts[1]);
        byte[] actualHash = Rfc2898DeriveBytes.Pbkdf2(pin, salt, 100_000, HashAlgorithmName.SHA256, 32);

        return CryptographicOperations.FixedTimeEquals(expectedHash, actualHash);
    }

    public async Task<(bool Success, string Message)> SetupPinAsync(
        Guid employeeId, string pin, CancellationToken ct)
    {
        if (pin.Length != 4 || !pin.All(char.IsDigit))
            return (false, "That doesn't look right. Please enter exactly 4 digits (e.g., 1234).");

        var employee = await _db.Set<Employee>().FindAsync([employeeId], ct);
        if (employee == null) return (false, "Employee not found.");

        employee.PinHash = HashPin(pin);
        employee.ResetPinAttempts();
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("PIN setup completed for employee {EmployeeId}", employeeId);

        return (true, "PIN set up successfully. You can now use it for secure actions.");
    }

    public async Task<(bool Success, string Message)> VerifyPinAsync(
        Guid employeeId, string pin, CancellationToken ct)
    {
        var employee = await _db.Set<Employee>().FindAsync([employeeId], ct);
        if (employee == null) return (false, "Employee not found.");

        if (employee.IsPinLocked)
        {
            var remaining = (employee.PinLockedUntil!.Value - DateTime.UtcNow).Minutes;
            return (false, $"Too many failed attempts. Account locked for {remaining} more minutes.");
        }

        if (!employee.HasPinSetup)
            return (false, "No PIN set up. Please set up your PIN first.");

        if (VerifyPin(pin, employee.PinHash!))
        {
            employee.ResetPinAttempts();
            await _db.SaveChangesAsync(ct);
            return (true, "PIN verified.");
        }

        employee.PinFailedAttempts++;
        _logger.LogWarning("PIN verification failed for employee {EmployeeId}, attempt {Attempt}", employeeId, employee.PinFailedAttempts);
        if (employee.PinFailedAttempts >= Employee.MaxPinAttempts)
        {
            _logger.LogWarning("Employee {EmployeeId} locked out after {MaxAttempts} failed PIN attempts", employeeId, Employee.MaxPinAttempts);
            employee.LockPin();
        }
        await _db.SaveChangesAsync(ct);

        var attemptsLeft = Employee.MaxPinAttempts - employee.PinFailedAttempts;
        return (false, attemptsLeft > 0
            ? $"Incorrect PIN. {attemptsLeft} attempt(s) remaining."
            : "Too many failed attempts. Account locked for 15 minutes.");
    }
}
