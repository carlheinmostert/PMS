using PMS.Infrastructure;
using PMS.WhatsApp.Conversations;
using PMS.WhatsApp.Conversations.Flows;
using PMS.WhatsApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddInfrastructure(builder.Configuration);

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
