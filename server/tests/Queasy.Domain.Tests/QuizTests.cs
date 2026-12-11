using Queasy.Domain.Quizzes;
using static Queasy.Domain.Tests.TestData;

namespace Queasy.Domain.Tests;

public class QuizTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    private static QuizQuestion Question(int correct = 0, int seconds = 20) =>
        new("Capital of Türkiye?", ["Ankara", "İstanbul", "İzmir"], correct, seconds);

    [Fact]
    public void New_quiz_records_owner_and_timestamps()
    {
        var quiz = new Quiz(Owner, "Geography", [Question()], T0);

        Assert.NotEqual(Guid.Empty, quiz.Id);
        Assert.Equal(Owner, quiz.OwnerId);
        Assert.Equal(T0, quiz.CreatedAt);
        Assert.Equal(T0, quiz.UpdatedAt);
    }

    [Fact]
    public void Update_replaces_title_and_questions()
    {
        var quiz = new Quiz(Owner, "Geography", [Question()], T0);

        quiz.Update("Cities", [Question(1), Question(2)], T0.AddDays(1));

        Assert.Equal("Cities", quiz.Title);
        Assert.Equal(2, quiz.Questions.Count);
        Assert.Equal(T0, quiz.CreatedAt);
        Assert.Equal(T0.AddDays(1), quiz.UpdatedAt);
    }

    [Fact]
    public void Quiz_that_could_not_be_played_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new Quiz(Owner, "Empty", [], T0));
        Assert.ThrowsAny<ArgumentException>(() => new Quiz(Owner, "Too fast", [Question(seconds: 1)], T0));
    }

    [Fact]
    public void Rejected_update_leaves_the_quiz_unchanged()
    {
        var quiz = new Quiz(Owner, "Geography", [Question()], T0);

        Assert.ThrowsAny<ArgumentException>(() => quiz.Update("Broken", [Question(correct: 7)], T0.AddDays(1)));

        Assert.Equal("Geography", quiz.Title);
        Assert.Single(quiz.Questions);
    }

    [Fact]
    public void Snapshot_carries_questions_as_they_are_played()
    {
        var quiz = new Quiz(Owner, "Geography", [Question(correct: 0, seconds: 15)], T0);

        var question = Assert.Single(quiz.ToSnapshot().Questions);

        Assert.Equal("Geography", quiz.ToSnapshot().Title);
        Assert.Equal(["Ankara", "İstanbul", "İzmir"], question.Options);
        Assert.Equal(TimeSpan.FromSeconds(15), question.TimeLimit);
    }
}
