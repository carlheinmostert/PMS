using Microsoft.Extensions.Logging.Abstractions;
using PMS.Infrastructure.Auth;

namespace PMS.Application.Tests.WhatsApp;

public class PinAuthServiceTests
{
    /// <summary>
    /// [W3] PIN hashing produces unique salted hashes
    /// </summary>
    [Fact]
    public void W3_HashPin_produces_different_hashes_for_same_pin()
    {
        var service = CreateService();
        var hash1 = service.HashPin("1234");
        var hash2 = service.HashPin("1234");
        Assert.NotEqual(hash1, hash2); // Different salts
    }

    /// <summary>
    /// [W3] PIN verification succeeds for correct PIN
    /// </summary>
    [Fact]
    public void W3_VerifyPin_returns_true_for_correct_pin()
    {
        var service = CreateService();
        var hash = service.HashPin("5678");
        Assert.True(service.VerifyPin("5678", hash));
    }

    /// <summary>
    /// [W3] PIN verification fails for wrong PIN
    /// </summary>
    [Fact]
    public void W3_VerifyPin_returns_false_for_wrong_pin()
    {
        var service = CreateService();
        var hash = service.HashPin("5678");
        Assert.False(service.VerifyPin("0000", hash));
    }

    /// <summary>
    /// [W3] PIN verification fails for malformed hash
    /// </summary>
    [Fact]
    public void W3_VerifyPin_returns_false_for_malformed_hash()
    {
        var service = CreateService();
        Assert.False(service.VerifyPin("1234", "not-a-valid-hash"));
    }

    private static PinAuthService CreateService()
    {
        // PinAuthService needs PmsDbContext but HashPin/VerifyPin are pure functions
        return new PinAuthService(null!, NullLogger<PinAuthService>.Instance);
    }
}
