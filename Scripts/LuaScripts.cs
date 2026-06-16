namespace RedisLeaderboard.Scripts;

internal static class LuaScripts
{
    // Returns: [startRank, member1, score1, member2, score2, ...]
    // startRank is 0-based. All values are strings.
    // Returns empty array if the player is not on the board.
    internal const string PlayerWindow = @"
        local rank = redis.call('ZREVRANK', KEYS[1], ARGV[1])
        if rank == false then return {} end
        local radius = tonumber(ARGV[2])
        local start  = math.max(0, rank - radius)
        local stop   = rank + radius
        local rows   = redis.call('ZREVRANGE', KEYS[1], start, stop, 'WITHSCORES')
        table.insert(rows, 1, tostring(start))
        return rows
    ";
}
