using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Hangfire;
using Hangfire.InMemory;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PMS.Domain.Enums;
using PMS.Infrastructure.Persistence;

namespace PMS.Api.Tests.TestFixtures;

public class ApiTestFixture : WebApplicationFactory<Program>
{
    private static readonly InMemoryDatabaseRoot _dbRoot = new();

    // Must match the key in appsettings / Program.cs fallback
    private const string JwtKey = "pms-dev-secret-key-must-be-at-least-32-chars";
    private const string JwtIssuer = "PMS";
    private const string JwtAudience = "PMS";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove ALL EF Core registrations to avoid dual-provider conflict.
            var efDescriptors = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<PmsDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    d.ServiceType == typeof(PmsDbContext) ||
                    (d.ServiceType.FullName?.StartsWith("Microsoft.EntityFrameworkCore") == true))
                .ToList();
            foreach (var d in efDescriptors) services.Remove(d);

            // Use a shared InMemoryDatabaseRoot so all scopes within this fixture
            // share the same in-memory database instance.
            services.AddDbContext<PmsDbContext>(options =>
                options.UseInMemoryDatabase("PmsApiTests", _dbRoot));

            // Remove Hangfire registrations that require PostgreSQL
            var hangfireDescriptors = services
                .Where(d =>
                    d.ServiceType.FullName?.StartsWith("Hangfire") == true ||
                    d.ImplementationType?.FullName?.StartsWith("Hangfire") == true)
                .ToList();
            foreach (var d in hangfireDescriptors) services.Remove(d);

            services.AddHangfire(config => config
                .UseInMemoryStorage(new InMemoryStorageOptions()));
        });
    }

    /// <summary>
    /// Creates an HttpClient with a valid JWT Bearer token for the given employee.
    /// </summary>
    public HttpClient CreateAuthenticatedClient(Guid employeeId, Role role = Role.HRAdmin)
    {
        var client = CreateClient();
        var token = GenerateTestToken(employeeId, role);
        client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static string GenerateTestToken(Guid employeeId, Role role)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtKey));
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, employeeId.ToString()),
            new Claim(ClaimTypes.Email, "test@test.co.za"),
            new Claim(ClaimTypes.Name, "Test User"),
            new Claim("role_flags", ((int)role).ToString())
        };

        var token = new JwtSecurityToken(
            issuer: JwtIssuer,
            audience: JwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
