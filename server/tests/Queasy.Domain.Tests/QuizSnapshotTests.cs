using Queasy.Domain.Quizzes;

namespace Queasy.Domain.Tests;

public class QuizSnapshotTests
{
    private static readonly TimeSpan Ten = TimeSpan.FromSeconds(10);

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void Question_accepts_two_to_four_options(int count)
    {
        var options = Enumerable.Range(1, count).Select(i => $"Option {i}").ToList();

        var question = new QuestionSnapshot("Pick one", options, 0, Ten);

        Assert.Equal(count, question.Options.Count);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Question_rejects_too_few_or_too_many_options(int count)
    {
        var options = Enumerable.Range(1, count).Select(i => $"Option {i}").ToList();

        Assert.Throws<ArgumentException>(() => new QuestionSnapshot("Pick one", options, 0, Ten));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void Correct_option_must_be_one_of_the_options(int index)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new QuestionSnapshot("Pick one", ["a", "b"], index, Ten));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(60)]
    public void Time_limit_accepts_5_to_60_seconds(int seconds)
    {
        var question = new QuestionSnapshot("Pick one", ["a", "b"], 0, TimeSpan.FromSeconds(seconds));

        Assert.Equal(TimeSpan.FromSeconds(seconds), question.TimeLimit);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(61)]
    public void Time_limit_outside_5_to_60_seconds_is_rejected(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new QuestionSnapshot("Pick one", ["a", "b"], 0, TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void Blank_option_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new QuestionSnapshot("Pick one", ["a", " "], 0, Ten));
    }

    [Fact]
    public void Quiz_needs_at_least_one_question()
    {
        Assert.Throws<ArgumentException>(() => new QuizSnapshot("Empty", []));
    }

    [Fact]
    public void Snapshot_is_not_affected_by_later_changes_to_the_source_lists()
    {
        var options = new List<string> { "a", "b" };
        var questions = new List<QuestionSnapshot> { new("Pick one", options, 0, Ten) };
        var quiz = new QuizSnapshot("Quiz", questions);

        options.Add("c");
        questions.Clear();

        Assert.Single(quiz.Questions);
        Assert.Equal(2, quiz.Questions[0].Options.Count);
    }
}
