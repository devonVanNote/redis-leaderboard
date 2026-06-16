using RedisLeaderboard.Scripts;
using StackExchange.Redis;

namespace RedisLeaderboard.Services;

public sealed class LeaderboardService(IConnectionMultiplexer connection, string leaderboardName) : ILeaderboardService
{
    private readonly IDatabase _db = connection.GetDatabase();
    private readonly RedisKey _key = $"leaderboard:{leaderboardName}";

    public async Task SubmitBestScoreAsync(string playerId, long score, DateTimeOffset submittedAt)
    {
        double composite = CompositeScore.Encode(score, submittedAt);
        await _db.SortedSetAddAsync(_key, playerId, composite, SortedSetWhen.GreaterThan);
    }

    public async Task<long?> GetRankAsync(string playerId)
    {
        // ZREVRANK returns 0-based position in descending order.
        // Rank 0 = highest score. We add 1 so callers see rank 1 at the top.
        // Returns null if the player isn't in the set.
        long? zeroBasedRank = await _db.SortedSetRankAsync(_key, playerId, Order.Descending);
        if (zeroBasedRank is null)
        {
            return null;
        }

        return zeroBasedRank.Value + 1;
    }

    // ZSCORE — O(1), just a direct member lookup.
    // Null if the player isn't on the board.
    public async Task<double?> GetScoreAsync(string playerId)
    {
        double? composite = await _db.SortedSetScoreAsync(_key, playerId);
        if (composite is null)
        {
            return null;
        }

        return CompositeScore.DecodeScore(composite.Value);
    }

    public async Task<IReadOnlyList<LeaderboardEntry>> GetTopAsync(int count)
    {
        if (count <= 0)
        {
            return Array.Empty<LeaderboardEntry>();
        }

        SortedSetEntry[] entries = await _db.SortedSetRangeByRankWithScoresAsync(
            _key,
            start: 0,
            stop: count - 1,
            order: Order.Descending
        );

        return MapEntries(entries, startRank: 1);
    }

    // ZCARD — returns the number of members in the set. O(1).
    public async Task<long> GetTotalPlayersAsync()
        => await _db.SortedSetLengthAsync(_key);

    public async Task<IReadOnlyList<LeaderboardEntry>> GetPlayerWindowAsync(
        string playerId,
        int radius)
    {
        long? zeroBasedRank = await _db.SortedSetRankAsync(_key, playerId, Order.Descending);
        if (zeroBasedRank is null)
        {
            return Array.Empty<LeaderboardEntry>();
        }

        long start = Math.Max(0, zeroBasedRank.Value - radius);
        long stop = zeroBasedRank.Value + radius;

        SortedSetEntry[] entries = await _db.SortedSetRangeByRankWithScoresAsync(
            _key,
            start,
            stop,
            Order.Descending
        );

        return MapEntries(entries, startRank: start + 1);
    }

    // Single round-trip version using a Lua script executed server-side.
    // Prefer this when running Redis Cluster and you cannot risk a topology
    // change between the two calls of GetPlayerWindowAsync.
    public async Task<IReadOnlyList<LeaderboardEntry>> GetPlayerWindowAtomicAsync(
        string playerId,
        int radius)
    {
        RedisResult rawResult = await _db.ScriptEvaluateAsync(
            LuaScripts.PlayerWindow,
            keys: [_key],
            values: [playerId, radius]
        );

        RedisResult[] items = (RedisResult[])rawResult!;
        if (items.Length == 0)
        {
            return [];
        }

        // First element is start rank (0-based), rest are member/score pairs
        long startRank = (long)items[0] + 1;

        // Slice off the first element so MapEntries sees a clean member/score array
        RedisResult[] pairs = items[1..];

        return MapEntries(pairs, startRank);
    }

    private static List<LeaderboardEntry> MapEntries(RedisResult[] items, long startRank)
    {
        // items is: [member1, score1, member2, score2, ...]
        // same flat structure Lua returns, offset already stripped by the caller
        List<LeaderboardEntry> result = new(items.Length / 2);
        long rank = startRank;

        for (int i = 0; i < items.Length; i += 2)
        {
            string playerId = (string)items[i]!;
            double composite = double.Parse((string)items[i + 1]!);
            long cleanScore = CompositeScore.DecodeScore(composite);
            result.Add(new LeaderboardEntry(playerId, cleanScore, rank));
            rank++;
        }

        return result;
    }

    private static IReadOnlyList<LeaderboardEntry> MapEntries(SortedSetEntry[] entries, long startRank)
    {
        List<LeaderboardEntry> result = new(entries.Length);
        long rank = startRank;
        foreach (SortedSetEntry entry in entries)
        {
            string playerId = entry.Element.ToString();
            long cleanScore = CompositeScore.DecodeScore(entry.Score);
            result.Add(new LeaderboardEntry(playerId, cleanScore, rank));
            rank++;
        }

        return result;
    }
}