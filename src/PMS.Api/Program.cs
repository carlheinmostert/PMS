using System.Text;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PMS.Api.Middleware;
using PMS.Infrastructure;
using PMS.Infrastructure.Jobs;
using PMS.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(options =>
    {
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter());
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(
            new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "PMS API", Version = "v1" });
});

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"))));

builder.Services.AddHangfireServer();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.UseSecurityTokenValidators = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "pms-dev-secret-key-must-be-at-least-32-chars"))
        };
    });

builder.Services.AddAuthorization();

// CORS for Blazor WASM frontend (development)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins("http://localhost:5038", "https://localhost:7131")
              .AllowAnyHeader()
              .AllowAnyMethod());
});

var app = builder.Build();

// Seed development data
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PmsDbContext>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }
    var forceReseed = args.Contains("--reseed");
    await SeedData.SeedAsync(db, force: forceReseed);
}

app.UseCors();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Hangfire dashboard (development only)
if (app.Environment.IsDevelopment())
{
    app.UseHangfireDashboard("/hangfire");
}

// Register recurring jobs using service-based API
var jobManager = app.Services.GetRequiredService<IRecurringJobManager>();
jobManager.AddOrUpdate<SageSyncJob>(
    "sage-sync-daily",
    job => job.ExecuteAsync(CancellationToken.None),
    Cron.Daily(2, 0)); // 2:00 AM daily

jobManager.AddOrUpdate<NotificationDispatchJob>(
    "notification-dispatch",
    job => job.ExecuteAsync(CancellationToken.None),
    "*/30 * * * * *"); // Every 30 seconds

jobManager.AddOrUpdate<GoalDeadlineReminderJob>(
    "goal-deadline-reminders",
    job => job.ExecuteAsync(CancellationToken.None),
    Cron.Daily(8, 0)); // 08:00 AM daily

jobManager.AddOrUpdate<SessionExpiryJob>(
    "session-expiry",
    job => job.ExecuteAsync(CancellationToken.None),
    "*/5 * * * *"); // Every 5 minutes

app.Run();

// Make Program accessible for WebApplicationFactory
public partial class Program { }
