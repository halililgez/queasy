using Queasy.Domain.Games;
using static Queasy.Domain.Tests.TestData;

namespace Queasy.Domain.Tests;

public class GameResultsTests
{
    [Fact]
    public void Equal_scores_share_a_rank_and_keep_join_order()
    {
        var game = StartedGame("alice", "bob", "carol", "dave");
        game.SubmitAnswer(game.PlayerNamed("bob").Id, 0, T0);             // 1000
        game.SubmitAnswer(game.PlayerNamed("carol").Id, 0, T0);           // 1000
        game.SubmitAnswer(game.PlayerNamed("dave").Id, 0, T0.AddSeconds(20)); // 500

        var leaderboard = game.GetLeaderboard();

        Assert.Equal(
            [(1, "bob", 1000), (1, "carol", 1000), (3, "dave", 500), (4, "alice", 0)],
            leaderboard.Select(e => (e.Rank, e.Nickname, e.Score)));
    }

    [Fact]
    public void Leaderboard_is_empty_without_players()
    {
        Assert.Empty(NewGame().GetLeaderboard());
    }

    [Fact]
    public void Answer_distribution_counts_choices_for_the_current_question()
    {
        var game = StartedGame("alice", "bob", "carol");
        game.SubmitAnswer(game.PlayerNamed("alice").Id, 0, T0.AddSeconds(1));
        game.SubmitAnswer(game.PlayerNamed("bob").Id, 2, T0.AddSeconds(1));
        game.SubmitAnswer(game.PlayerNamed("carol").Id, 2, T0.AddSeconds(1));

        Assert.Equal([1, 0, 2], game.GetAnswerDistribution());
    }

    [Fact]
    public void Answer_distribution_is_empty_before_the_first_question()
    {
        Assert.Empty(GameWithPlayers("alice").GetAnswerDistribution());
    }
}
