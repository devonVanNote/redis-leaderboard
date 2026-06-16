namespace RedisLeaderboard;

public static class CompositeScore
{
    // Must be larger than any Unix timestamp in seconds you'll ever see.
    // Unix seconds today are ~1.75 billion. 1e10 stays valid until year 2286.
    // Keeping this as the divisor ensures inverseTime stays in (0, 1).
    private const double TimeScale = 1e10;

    public static double Encode(long score, DateTimeOffset submittedAt)
    {
        long seconds = submittedAt.ToUnixTimeSeconds();

        // Earlier time → larger inverseTime → higher rank at equal score
        double inverseTime = (TimeScale - seconds) / TimeScale;

        // inverseTime is always between 0 and 1, so the integer part
        // (the gameplay score) is never disturbed
        return score + inverseTime;
    }

    public static long DecodeScore(double composite)
    {
        // Floor strips the fractional tiebreak, leaving just the gameplay score
        return (long)Math.Floor(composite);
    }
}