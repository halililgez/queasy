using Queasy.Domain.Games;

namespace Queasy.Application.Games;

// Messages exchanged with game clients. None of them carries the correct option
// before a question is closed: QuestionView deliberately has no such field.

public sealed record PlayerInfo(Guid Id, string Nickname, bool IsConnected);

public sealed record LobbyState(string RoomCode, string QuizTitle, IReadOnlyList<PlayerInfo> Players);

/// <summary>
/// A running question. Clients count down from <see cref="RemainingMilliseconds"/>,
/// measured on the server when the message is sent, so their own clocks never matter.
/// </summary>
public sealed record QuestionView(
    int Index,
    int TotalQuestions,
    string Text,
    IReadOnlyList<string> Options,
    int TimeLimitSeconds,
    int RemainingMilliseconds);

public sealed record AnswerProgress(int Answered, int TotalPlayers);

public sealed record QuestionResult(int QuestionIndex, int CorrectOptionIndex, IReadOnlyList<int> Distribution);

public sealed record Standing(int Rank, Guid PlayerId, string Nickname, int Score);

public sealed record LeaderboardView(IReadOnlyList<Standing> Standings);

/// <summary>What one player sees when a question closes.</summary>
public sealed record PlayerResult(
    int QuestionIndex,
    int CorrectOptionIndex,
    int? ChosenOptionIndex,
    bool IsCorrect,
    int Points,
    int TotalScore,
    int Rank,
    int TotalPlayers);

public sealed record PlayerStanding(int Rank, int Score, int TotalPlayers);

public sealed record PlayerFinalResult(PlayerStanding Standing, IReadOnlyList<Standing> Podium);

public enum GameCancelReason
{
    HostCancelled,
    HostLeft,

    /// <summary>Nothing happened in the game for too long, so the server closed it.</summary>
    Idle,
}

public sealed record GameCreated(string RoomCode);

public sealed record PlayerJoined(Guid PlayerId, string Nickname, string PlayerToken, string QuizTitle);

/// <summary>Everything a host screen needs to redraw itself after reconnecting.</summary>
public sealed record HostGameState(
    GamePhase Phase,
    LobbyState Lobby,
    QuestionView? Question,
    AnswerProgress? Progress,
    QuestionResult? Result,
    LeaderboardView? Leaderboard);

/// <summary>Everything a player screen needs to redraw itself after reconnecting.</summary>
public sealed record PlayerGameState(
    GamePhase Phase,
    Guid PlayerId,
    string Nickname,
    string QuizTitle,
    QuestionView? Question,
    bool HasAnswered,
    PlayerResult? LastResult,
    PlayerStanding Standing,
    IReadOnlyList<Standing>? Podium);
