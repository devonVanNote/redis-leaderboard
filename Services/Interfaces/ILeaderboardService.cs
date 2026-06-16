namespace RedisLeaderboard.Services;

public sealed record LeaderboardEntry(string PlayerId, double Score, long Rank);

public interface ILeaderboardService
{
    // Submit a score — but only keep it if it beats the player's current best
    Task SubmitBestScoreAsync(string playerId, long score, DateTimeOffset submittedAt);
    // Read operations
    Task<long?> GetRankAsync(string playerId);
    Task<double?> GetScoreAsync(string playerId);
    Task<IReadOnlyList<LeaderboardEntry>> GetTopAsync(int count);
    Task<long> GetTotalPlayersAsync();
    Task<IReadOnlyList<LeaderboardEntry>> GetPlayerWindowAsync(string playerId, int radius);
    Task<IReadOnlyList<LeaderboardEntry>> GetPlayerWindowAtomicAsync(string playerId, int radius);
}