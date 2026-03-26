using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using PMS.Infrastructure.Persistence;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;
using PMS.WhatsApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Minimal DB registration for WhatsApp-specific entities (ConversationSession, MessageLog)
builder.Services.AddDbContext<PmsDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Data Protection for encrypting AuthToken at rest
builder.Services.AddDataProtection();

// WhatsApp services
builder.Services.AddScoped<IConversationFlow, MainMenuFlow>();
builder.Services.AddScoped<IConversationFlow, GoalProgressFlow>();
builder.Services.AddScoped<IConversationFlow, GoalDetailFlow>();
builder.Services.AddScoped<IConversationFlow, SimpleGoalUpdateFlow>();
builder.Services.AddScoped<IConversationFlow, KrUpdateFlow>();
builder.Services.AddScoped<ConversationEngine>();
builder.Services.AddScoped<WhatsAppApiClient>();
builder.Services.AddHttpClient<WhatsAppApiClient>();

// PMS API client -- all business logic goes through the API
builder.Services.AddHttpClient<PmsApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["PmsApi:BaseUrl"] ?? "http://localhost:5191");
});

var app = builder.Build();

app.MapControllers();
app.Run();

// Make Program class accessible for WebApplicationFactory in integration tests
public partial class Program { }
