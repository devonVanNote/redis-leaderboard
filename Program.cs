using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RedisLeaderboard.Services;
using StackExchange.Redis;

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    string redisConnectionString = "localhost:6379";
    return ConnectionMultiplexer.Connect(redisConnectionString);
});

builder.Services.AddSingleton<ILeaderboardService, LeaderboardService>(sp =>
{
    IConnectionMultiplexer connection = sp.GetRequiredService<IConnectionMultiplexer>();
    return new LeaderboardService(connection, "global");
});

IHost host = builder.Build();

ILeaderboardService leaderboard = host.Services.GetRequiredService<ILeaderboardService>();

DateTimeOffset t1 = DateTimeOffset.UtcNow;
DateTimeOffset t2 = t1.AddSeconds(5);
DateTimeOffset t3 = t1.AddSeconds(10);

await leaderboard.SubmitBestScoreAsync("player_A", 9800, t1); // first
await leaderboard.SubmitBestScoreAsync("player_B", 9800, t2); // second
await leaderboard.SubmitBestScoreAsync("player_C", 9800, t3); // third

Console.WriteLine("=== Tied scores, broken by submission time ===");
IReadOnlyList<LeaderboardEntry> top = await leaderboard.GetTopAsync(3);
foreach (LeaderboardEntry entry in top)
{
    Console.WriteLine($"#{entry.Rank}  {entry.PlayerId,-12}  {entry.Score}");
}