namespace Queasy.Domain.Games;

/// <summary>
/// The single source of truth for scoring. A correct answer earns between
/// <see cref="MinPoints"/> (at the deadline) and <see cref="MaxPoints"/> (instantly),
/// falling linearly with the response time. Wrong or late answers earn nothing.
/// </summary>
public static class ScoreCalculator
{
    public const int MaxPoints = 1000;
    public const int MinPoints = 500;

    public static int Calculate(bool isCorrect, TimeSpan responseTime, TimeSpan timeLimit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeLimit, TimeSpan.Zero);

        if (!isCorrect || responseTime > timeLimit)
        {
            return 0;
        }

        var elapsedFraction = Math.Clamp(responseTime / timeLimit, 0d, 1d);
        var points = MaxPoints - ((MaxPoints - MinPoints) * elapsedFraction);

        return (int)Math.Round(points, MidpointRounding.AwayFromZero);
    }
}
