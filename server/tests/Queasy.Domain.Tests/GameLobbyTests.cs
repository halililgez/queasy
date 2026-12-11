using Queasy.Domain.Games;
using static Queasy.Domain.Tests.TestData;

namespace Queasy.Domain.Tests;

public class GameLobbyTests
{
    [Fact]
    public void New_game_waits_in_the_lobby_without_a_question()
    {
        var game = NewGame();

        Assert.Equal(GamePhase.Lobby, game.Phase);
        Assert.Equal(-1, game.CurrentQuestionIndex);
        Assert.Null(game.CurrentQuestion);
        Assert.Empty(game.Players);
    }

    [Fact]
    public void Player_joins_with_a_trimmed_nickname_and_zero_score()
    {
        var game = NewGame();

        var result = game.Join("  alice ");

        Assert.True(result.IsSuccess);
        Assert.Equal("alice", result.Value.Nickname);
        Assert.Equal(0, result.Value.Score);
        Assert.Same(result.Value, game.FindPlayer(result.Value.Id));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("   ")]
    [InlineData("abcdefghijklmnopq")]
    [InlineData("bad\nname")]
    public void Invalid_nickname_is_rejected(string nickname)
    {
        var game = NewGame();

        var result = game.Join(nickname);

        Assert.Equal(GameErrors.NicknameInvalid, result.Error);
        Assert.Empty(game.Players);
    }

    [Fact]
    public void Nicknames_are_unique_ignoring_case()
    {
        var game = GameWithPlayers("Alice");

        var result = game.Join(" ALICE");

        Assert.Equal(GameErrors.NicknameTaken, result.Error);
        Assert.Single(game.Players);
    }

    [Fact]
    public void Game_cannot_start_without_players()
    {
        var game = NewGame();

        var result = game.Start(T0);

        Assert.Equal(GameErrors.NoPlayers, result.Error);
        Assert.Equal(GamePhase.Lobby, game.Phase);
    }

    [Fact]
    public void Starting_opens_the_first_question_with_a_server_side_deadline()
    {
        var game = GameWithPlayers("alice");

        var result = game.Start(T0);

        Assert.True(result.IsSuccess);
        Assert.Equal(GamePhase.Question, game.Phase);
        Assert.Equal(0, game.CurrentQuestionIndex);
        Assert.Equal(T0, game.QuestionStartedAt);
        Assert.Equal(T0 + TimeLimit, game.QuestionDeadline);
    }

    [Fact]
    public void Nobody_can_join_after_the_game_has_started()
    {
        var game = StartedGame("alice");

        var result = game.Join("bob");

        Assert.Equal("game.wrong_phase", result.Error?.Code);
        Assert.Single(game.Players);
    }

    [Fact]
    public void Game_cannot_start_twice()
    {
        var game = StartedGame("alice");

        var result = game.Start(T0.AddSeconds(1));

        Assert.Equal("game.wrong_phase", result.Error?.Code);
        Assert.Equal(T0, game.QuestionStartedAt);
    }
}
