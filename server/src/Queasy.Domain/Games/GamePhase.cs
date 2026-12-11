namespace Queasy.Domain.Games;

/// <summary>
/// Lobby → Question → Reveal → Leaderboard → (next Question …) → Finished.
/// Any phase before Finished can move to Cancelled.
/// </summary>
public enum GamePhase
{
    Lobby,
    Question,
    Reveal,
    Leaderboard,
    Finished,
    Cancelled,
}
