using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Shared;
using Web.Components;
using Web.Data;
using Web.Hubs;
using Web.Repositories;
using Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddControllers();

// Configure Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Starcraft Bot API",
        Version = "v1",
        Description = "API for controlling Starcraft bot and managing match history",
        Contact = new OpenApiContact
        {
            Name = "Starcraft Bot Team"
        }
    });

    // Include XML comments for better documentation
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Configure Entity Framework Core with SQLite
builder.Services.AddDbContext<StarcraftDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") 
        ?? "Data Source=starcraft.db"));

// Register Repository Pattern
builder.Services.AddScoped<IMatchRepository, MatchRepository>();
builder.Services.AddScoped<IGameEventRepository, GameEventRepository>();

// Register Bot and Services
// Bot needs API URL to make HTTP calls for match recording
var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7777";
builder.Services.AddSingleton(sp => new MyStarcraftBot(apiBaseUrl));
builder.Services.AddSingleton<StarCraftService>();
builder.Services.AddSingleton<UserPreferencesService>();

// Add SignalR
builder.Services.AddSignalR();

// Add Background Service for real-time broadcasting
builder.Services.AddHostedService<GameStateBroadcastService>();

var app = builder.Build();

// Apply database migrations
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<StarcraftDbContext>();

    // Use EnsureCreated for testing environment to avoid migration conflicts
    if (app.Environment.EnvironmentName == "Testing")
    {
        dbContext.Database.EnsureCreated();
    }
    else
    {
        dbContext.Database.Migrate();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
else
{
    // Enable Swagger in development
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Starcraft Bot API v1");
        options.RoutePrefix = "swagger";
        options.DocumentTitle = "Starcraft Bot API Documentation";
    });
}

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

// Map SignalR Hub
app.MapHub<GameStateHub>("/hubs/gamestate");

// Map API Controllers
app.MapControllers();

var starcraftService = app.Services.GetRequiredService<StarCraftService>();

app.Run();

starcraftService.StopAndReset();

// Make the Program class accessible for testing
public partial class Program { }
