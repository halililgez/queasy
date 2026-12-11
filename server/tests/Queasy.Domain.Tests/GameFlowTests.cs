using Queasy.Domain.Games;
using static Queasy.Domain.Tests.TestData;

namespace Queasy.Domain.Tests;

public class GameFlowTests
{
    [Fact]
    public void Question_cannot_close_while_time_remains_and_answers_are_missing()
    {
        var game = StartedGame("alice", "bob");
        game.SubmitAnswer(game.PlayerNamed("alice").Id, 0, T0.AddSeconds(1));

        var result = game.CloseQuestion(T0.AddSeconds(2));

        Assert.Equal(GameErrors.QuestionStillOpen, result.Error);
        Assert.Equal(GamePhase.Question, game.Phase);
    }

    [Fact]
    public void Question_closes_when_time_is_up()
    {
        var game = StartedGame("alice", "bob");

        var result = game.CloseQuestion(T0 + TimeLimit);

        Assert.True(result.IsSuccess);
        Assert.Equal(GamePhase.Reveal, game.Phase);
    }

    [Fact]
    public void Question_closes_early_once_everyone_has_answered()
    {
        var game = StartedGame("alice", "bob");
        game.SubmitAnswer(game.PlayerNamed("alice").Id, 0, T0.AddSeconds(1));
        game.SubmitAnswer(game.PlayerNamed("bob").Id, 1, T0.AddSeconds(2));

        var result = game.CloseQuestion(T0.AddSeconds(2));

        Assert.True(result.IsSuccess);
        Assert.Equal(GamePhase.Reveal, game.Phase);
    }

    [Fact]
    public void Reveal_leads_to_the_leaderboard()
    {
        var game = StartedGame();
        game.CloseQuestion(T0 + TimeLimit);

        Assert.True(game.ShowLeaderboard().IsSuccess);
        Assert.Equal(GamePhase.Leaderboard, game.Phase);
    }

    [Fact]
    public void Advancing_from_the_leaderboard_opens_the_next_question_with_a_fresh_deadline()
    {
        var game = StartedGame();
        game.CloseQuestion(T0 + TimeLimit);
        game.ShowLeaderboard();
        var next = T0.AddMinutes(1);

        var result = game.Advance(next);

        Assert.True(result.IsSuccess);
        Assert.Equal(GamePhase.Question, game.Phase);
        Assert.Equal(1, game.CurrentQuestionIndex);
        Assert.Equal(next, game.QuestionStartedAt);
        Assert.Equal(next + TimeLimit, game.QuestionDeadline);
    }

    [Fact]
    public void Advancing_after_the_last_question_finishes_the_game()
    {
        var game = GameWithPlayers("alice");
        game.Start(T0);
        PlayToLeaderboard(game);
        game.Advance(T0.AddMinutes(1));
        PlayToLeaderboard(game);

        Assert.True(game.IsLastQuestion);
        Assert.True(game.Advance(T0.AddMinutes(2)).IsSuccess);
        Assert.Equal(GamePhase.Finished, game.Phase);
        Assert.True(game.IsOver);
    }

    public static TheoryData<GamePhase, string> InvalidTransitions => new()
    {
        { GamePhase.Lobby, nameof(Game.CloseQuestion) },
        { GamePhase.Lobby, nameof(Game.ShowLeaderboard) },
        { GamePhase.Lobby, nameof(Game.Advance) },
        { GamePhase.Question, nameof(Game.Start) },
        { GamePhase.Question, nameof(Game.ShowLeaderboard) },
        { GamePhase.Question, nameof(Game.Advance) },
        { GamePhase.Reveal, nameof(Game.Start) },
        { GamePhase.Reveal, nameof(Game.CloseQuestion) },
        { GamePhase.Reveal, nameof(Game.Advance) },
        { GamePhase.Leaderboard, nameof(Game.Start) },
        { GamePhase.Leaderboard, nameof(Game.CloseQuestion) },
        { GamePhase.Leaderboard, nameof(Game.ShowLeaderboard) },
        { GamePhase.Finished, nameof(Game.Start) },
        { GamePhase.Finished, nameof(Game.CloseQuestion) },
        { GamePhase.Finished, nameof(Game.ShowLeaderboard) },
        { GamePhase.Finished, nameof(Game.Advance) },
        { GamePhase.Finished, nameof(Game.Cancel) },
        { GamePhase.Cancelled, nameof(Game.Start) },
        { GamePhase.Cancelled, nameof(Game.CloseQuestion) },
        { GamePhase.Cancelled, nameof(Game.ShowLeaderboard) },
        { GamePhase.Cancelled, nameof(Game.Advance) },
        { GamePhase.Cancelled, nameof(Game.Cancel) },
    };

    [Theory]
    [MemberData(nameof(InvalidTransitions))]
    public void Invalid_transitions_are_rejected_and_leave_the_phase_unchanged(GamePhase phase, string action)
    {
        var game = GameIn(phase);
        var later = T0.AddHours(1);

        var result = action switch
        {
            nameof(Game.Start) => game.Start(later),
            nameof(Game.CloseQuestion) => game.CloseQuestion(later),
            nameof(Game.ShowLeaderboard) => game.ShowLeaderboard(),
            nameof(Game.Advance) => game.Advance(later),
            nameof(Game.Cancel) => game.Cancel(),
            _ => throw new ArgumentOutOfRangeException(nameof(action)),
        };

        Assert.Equal("game.wrong_phase", result.Error?.Code);
        Assert.Equal(phase, game.Phase);
    }

    [Theory]
    [InlineData(GamePhase.Lobby)]
    [InlineData(GamePhase.Question)]
    [InlineData(GamePhase.Reveal)]
    [InlineData(GamePhase.Leaderboard)]
    public void Game_can_be_cancelled_from_any_active_phase(GamePhase phase)
    {
        var game = GameIn(phase);

        Assert.True(game.Cancel().IsSuccess);
        Assert.Equal(GamePhase.Cancelled, game.Phase);
        Assert.True(game.IsOver);
    }

    [Fact]
    public void Scores_accumulate_over_a_full_game()
    {
        var game = GameWithPlayers("alice", "bob", "carol");
        var (alice, bob, carol) = (game.PlayerNamed("alice"), game.PlayerNamed("bob"), game.PlayerNamed("carol"));

        game.Start(T0);
        game.SubmitAnswer(alice.Id, 0, T0);                // correct, instant: 1000
        game.SubmitAnswer(bob.Id, 0, T0.AddSeconds(10));   // correct, half time: 750
        game.SubmitAnswer(carol.Id, 2, T0.AddSeconds(1));  // wrong: 0
        game.CloseQuestion(T0.AddSeconds(10));
        game.ShowLeaderboard();

        var q2 = T0.AddMinutes(1);
        game.Advance(q2);
        game.SubmitAnswer(bob.Id, 0, q2.AddSeconds(5));    // correct: 875
        game.SubmitAnswer(carol.Id, 0, q2.AddSeconds(20)); // correct at deadline: 500
        game.CloseQuestion(q2 + TimeLimit);                // alice never answered
        game.ShowLeaderboard();
        game.Advance(q2.AddMinutes(1));

        Assert.Equal(GamePhase.Finished, game.Phase);
        Assert.Equal([1625, 1000, 500], game.GetLeaderboard().Select(e => e.Score));
        Assert.Equal(["bob", "alice", "carol"], game.GetLeaderboard().Select(e => e.Nickname));
        Assert.Equal(5, game.Answers.Count);
    }

    private static void PlayToLeaderboard(Game game)
    {
        Assert.True(game.CloseQuestion(game.QuestionDeadline!.Value).IsSuccess);
        Assert.True(game.ShowLeaderboard().IsSuccess);
    }

    private static Game GameIn(GamePhase phase)
    {
        var game = GameWithPlayers("alice");

        if (phase == GamePhase.Lobby)
        {
            return game;
        }

        if (phase == GamePhase.Cancelled)
        {
            game.Cancel();
            return game;
        }

        // A one-question quiz reaches Finished in a single round.
        game = new Game(RoomCode.Generate(), Quiz(questionCount: 1));
        game.Join("alice");
        game.Start(T0);

        if (phase >= GamePhase.Reveal)
        {
            game.CloseQuestion(T0 + TimeLimit);
        }

        if (phase >= GamePhase.Leaderboard)
        {
            game.ShowLeaderboard();
        }

        if (phase == GamePhase.Finished)
        {
            game.Advance(T0.AddMinutes(1));
        }

        Assert.Equal(phase, game.Phase);
        return game;
    }
}
