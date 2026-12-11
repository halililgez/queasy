namespace Queasy.Application.Games;

/// <summary>Messages the server pushes to the host screen.</summary>
public interface IHostClient
{
    Task LobbyUpdated(LobbyState lobby);

    Task QuestionStarted(QuestionView question);

    Task AnswerProgressUpdated(AnswerProgress progress);

    Task QuestionClosed(QuestionResult result);

    Task LeaderboardShown(LeaderboardView leaderboard);

    Task GameFinished(LeaderboardView leaderboard);

    Task GameCancelled(GameCancelReason reason);
}

/// <summary>Messages the server pushes to a player's phone.</summary>
public interface IPlayerClient
{
    Task QuestionStarted(QuestionView question);

    Task QuestionClosed(PlayerResult result);

    Task LeaderboardShown(PlayerStanding standing);

    Task GameFinished(PlayerFinalResult result);

    Task GameCancelled(GameCancelReason reason);

    Task HostConnectionChanged(bool isConnected);
}

/// <summary>
/// Reaches connected clients by connection id. Implemented over SignalR hub contexts,
/// which keeps the game engine free of any transport dependency.
/// </summary>
public interface IGameClients
{
    IHostClient Host(string connectionId);

    IPlayerClient Player(string connectionId);

    IPlayerClient Players(IReadOnlyList<string> connectionIds);
}
