using Queasy.Domain.Games;
using static Queasy.Domain.Tests.TestData;

namespace Queasy.Domain.Tests;

public class GameAnswerTests
{
    private const int Correct = 0;
    private const int Wrong = 1;

    [Fact]
    public void Correct_answer_is_scored_from_the_server_side_response_time()
    {
        var game = StartedGame("alice", "bob");
        var alice = game.PlayerNamed("alice");

        var result = game.SubmitAnswer(alice.Id, Correct, T0.AddSeconds(5));

        Assert.True(result.IsSuccess);
        Assert.Equal(TimeSpan.FromSeconds(5), result.Value.ResponseTime);
        Assert.True(result.Value.IsCorrect);
        Assert.Equal(875, result.Value.Points);
        Assert.Equal(875, alice.Score);
    }

    [Fact]
    public void Wrong_answer_is_accepted_but_scores_nothing()
    {
        var game = StartedGame("alice", "bob");
        var alice = game.PlayerNamed("alice");

        var result = game.SubmitAnswer(alice.Id, Wrong, T0.AddSeconds(1));

        Assert.True(result.IsSuccess);
        Assert.False(result.Value.IsCorrect);
        Assert.Equal(0, alice.Score);
    }

    [Fact]
    public void Answer_exactly_at_the_deadline_still_counts()
    {
        var game = StartedGame("alice", "bob");
        var alice = game.PlayerNamed("alice");

        var result = game.SubmitAnswer(alice.Id, Correct, T0 + TimeLimit);

        Assert.Equal(ScoreCalculator.MinPoints, result.Value.Points);
    }

    [Fact]
    public void Answer_after_the_deadline_is_rejected()
    {
        var game = StartedGame("alice", "bob");
        var alice = game.PlayerNamed("alice");

        var result = game.SubmitAnswer(alice.Id, Correct, T0 + TimeLimit + TimeSpan.FromMilliseconds(1));

        Assert.Equal(GameErrors.AnswerTooLate, result.Error);
        Assert.Empty(game.Answers);
        Assert.Equal(0, alice.Score);
    }

    [Fact]
    public void Second_answer_to_the_same_question_is_rejected_and_the_first_one_kept()
    {
        var game = StartedGame("alice", "bob");
        var alice = game.PlayerNamed("alice");
        game.SubmitAnswer(alice.Id, Wrong, T0.AddSeconds(1));

        var result = game.SubmitAnswer(alice.Id, Correct, T0.AddSeconds(2));

        Assert.Equal(GameErrors.AlreadyAnswered, result.Error);
        var answer = Assert.Single(game.Answers);
        Assert.Equal(Wrong, answer.OptionIndex);
        Assert.Equal(0, alice.Score);
    }

    [Fact]
    public void Repeating_an_answer_after_the_deadline_reports_it_as_already_answered()
    {
        var game = StartedGame("alice", "bob");
        var alice = game.PlayerNamed("alice");
        game.SubmitAnswer(alice.Id, Correct, T0.AddSeconds(1));

        var result = game.SubmitAnswer(alice.Id, Correct, T0 + TimeLimit + TimeSpan.FromSeconds(1));

        Assert.Equal(GameErrors.AlreadyAnswered, result.Error);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void Option_outside_the_question_is_rejected(int option)
    {
        var game = StartedGame("alice", "bob");

        var result = game.SubmitAnswer(game.PlayerNamed("alice").Id, option, T0.AddSeconds(1));

        Assert.Equal(GameErrors.OptionOutOfRange, result.Error);
        Assert.Empty(game.Answers);
    }

    [Fact]
    public void Unknown_player_cannot_answer()
    {
        var game = StartedGame("alice", "bob");

        var result = game.SubmitAnswer(PlayerId.New(), Correct, T0.AddSeconds(1));

        Assert.Equal(GameErrors.PlayerNotFound, result.Error);
    }

    [Fact]
    public void Nobody_can_answer_in_the_lobby()
    {
        var game = GameWithPlayers("alice");

        var result = game.SubmitAnswer(game.PlayerNamed("alice").Id, Correct, T0);

        Assert.Equal("game.wrong_phase", result.Error?.Code);
    }

    [Fact]
    public void Nobody_can_answer_once_the_question_is_closed()
    {
        var game = StartedGame("alice", "bob");
        game.CloseQuestion(T0 + TimeLimit);

        var result = game.SubmitAnswer(game.PlayerNamed("alice").Id, Correct, T0 + TimeLimit);

        Assert.Equal("game.wrong_phase", result.Error?.Code);
    }

    [Fact]
    public void Tracks_when_every_player_has_answered()
    {
        var game = StartedGame("alice", "bob");

        game.SubmitAnswer(game.PlayerNamed("alice").Id, Correct, T0.AddSeconds(1));
        Assert.False(game.HaveAllPlayersAnswered);

        game.SubmitAnswer(game.PlayerNamed("bob").Id, Wrong, T0.AddSeconds(2));
        Assert.True(game.HaveAllPlayersAnswered);
    }

    [Fact]
    public void Answers_to_the_previous_question_do_not_count_for_the_next_one()
    {
        var game = StartedGame("alice");
        var alice = game.PlayerNamed("alice");
        game.SubmitAnswer(alice.Id, Correct, T0);
        game.CloseQuestion(T0);
        game.ShowLeaderboard();
        game.Advance(T0.AddSeconds(30));

        Assert.False(game.HaveAllPlayersAnswered);
        var result = game.SubmitAnswer(alice.Id, Correct, T0.AddSeconds(30));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.QuestionIndex);
        Assert.Equal(2000, alice.Score);
    }
}
