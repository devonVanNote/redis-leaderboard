using RedisLeaderboard.Components;
using RedisLeaderboard.Services;
using StackExchange.Redis;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    string connectionString = builder.Configuration["REDIS_CONNECTION_STRING"] ?? "localhost:6379";
    return ConnectionMultiplexer.Connect(connectionString);
});

builder.Services.AddSingleton<ILeaderboardService, LeaderboardService>(sp =>
{
    IConnectionMultiplexer connection = sp.GetRequiredService<IConnectionMultiplexer>();
    return new LeaderboardService(connection, "global");
});

WebApplication app = builder.Build();

app.MapStaticAssets();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
