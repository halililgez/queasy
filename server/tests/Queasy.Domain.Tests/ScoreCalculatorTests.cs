using Queasy.Domain.Games;

namespace Queasy.Domain.Tests;

public class ScoreCalculatorTests
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData(0, 1000)]
    [InlineData(5, 875)]
    [InlineData(10, 750)]
    [InlineData(15, 625)]
    [InlineData(20, 500)]
    public void Correct_answer_scores_from_1000_down_to_500_linearly(double seconds, int expected)
    {
        Assert.Equal(expected, ScoreCalculator.Calculate(true, TimeSpan.FromSeconds(seconds), Limit));
    }

    [Fact]
    public void Wrong_answer_scores_nothing()
    {
        Assert.Equal(0, ScoreCalculator.Calculate(false, TimeSpan.Zero, Limit));
    }

    [Fact]
    public void Answer_after_the_time_limit_scores_nothing()
    {
        Assert.Equal(0, ScoreCalculator.Calculate(true, Limit + TimeSpan.FromMilliseconds(1), Limit));
    }

    [Fact]
    public void Negative_response_time_is_treated_as_instant()
    {
        Assert.Equal(1000, ScoreCalculator.Calculate(true, TimeSpan.FromSeconds(-1), Limit));
    }

    [Fact]
    public void Points_are_rounded_to_the_nearest_whole_number()
    {
        // 1000 - 500 * (1 / 3) = 833.33
        Assert.Equal(833, ScoreCalculator.Calculate(true, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public void Faster_answers_never_score_less()
    {
        var scores = Enumerable.Range(0, 201)
            .Select(ms => ScoreCalculator.Calculate(true, TimeSpan.FromMilliseconds(ms * 100), Limit))
            .ToList();

        Assert.Equal(scores.OrderByDescending(s => s), scores);
        Assert.All(scores, s => Assert.InRange(s, ScoreCalculator.MinPoints, ScoreCalculator.MaxPoints));
    }

    [Fact]
    public void Time_limit_must_be_positive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ScoreCalculator.Calculate(true, TimeSpan.Zero, TimeSpan.Zero));
    }
}
