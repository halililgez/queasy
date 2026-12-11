using Queasy.Domain.Games;
using Queasy.Domain.Quizzes;

namespace Queasy.Domain.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset T0 = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    public static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(20);

    /// <summary>Every question has three options and the first one is correct.</summary>
    public static QuizSnapshot Quiz(int questionCount = 2) =>
        new("General knowledge", [.. Enumerable.Range(1, questionCount).Select(i => Question($"Question {i}"))]);

    public static QuestionSnapshot Question(string text = "2 + 2 = ?") =>
        new(text, ["4", "3", "5"], correctOptionIndex: 0, TimeLimit);

    public static Game NewGame(int questionCount = 2) => new(RoomCode.Generate(), Quiz(questionCount));

    public static Game GameWithPlayers(params string[] nicknames)
    {
        var game = NewGame();
        foreach (var nickname in nicknames)
        {
            Assert.True(game.Join(nickname).IsSuccess);
        }

        return game;
    }

    public static Game StartedGame(params string[] nicknames)
    {
        var game = GameWithPlayers(nicknames.Length == 0 ? ["alice", "bob"] : nicknames);
        Assert.True(game.Start(T0).IsSuccess);
        return game;
    }

    public static Player PlayerNamed(this Game game, string nickname) =>
        game.Players.Single(p => p.Nickname == nickname);
}
