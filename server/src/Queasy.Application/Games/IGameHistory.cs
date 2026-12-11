namespace Queasy.Application.Games;

public sealed record FinishedGame(
    Guid Id,
    Guid HostId,
    Guid QuizId,
    string QuizTitle,
    DateTimeOffset StartedAt,
    DateTimeOffset FinishedAt,
    IReadOnlyList<Standing> Standings,
    IReadOnlyList<FinishedQuestion> Questions);

public sealed record FinishedQuestion(string Text, int CorrectOptionIndex, IReadOnlyList<int> Distribution);

public sealed record GameHistoryEntry(
    Guid Id,
    string QuizTitle,
    DateTimeOffset FinishedAt,
    int PlayerCount,
    IReadOnlyList<Standing> Podium);

/// <summary>Stores finished games so hosts can look back at them.</summary>
public interface IGameHistory
{
    Task SaveAsync(FinishedGame game, CancellationToken cancellationToken);

    Task<IReadOnlyList<GameHistoryEntry>> ListAsync(Guid hostId, CancellationToken cancellationToken);
}
