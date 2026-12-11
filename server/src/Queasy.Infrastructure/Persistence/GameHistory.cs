using Microsoft.EntityFrameworkCore;
using Queasy.Application.Games;

namespace Queasy.Infrastructure.Persistence;

/// <summary>
/// Used by long-lived game rooms, so it opens a short-lived context per call
/// instead of depending on a request-scoped one.
/// </summary>
internal sealed class GameHistory(IDbContextFactory<QueasyDbContext> contexts) : IGameHistory
{
    private const int PageSize = 50;

    public async Task SaveAsync(FinishedGame game, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);

        db.Games.Add(new GameRecord
        {
            Id = game.Id,
            HostId = game.HostId,
            QuizId = game.QuizId,
            QuizTitle = game.QuizTitle,
            StartedAt = game.StartedAt,
            FinishedAt = game.FinishedAt,
            PlayerCount = game.Standings.Count,
            Standings = [.. game.Standings.Select(s => new GameRecordStanding
            {
                Rank = s.Rank,
                PlayerId = s.PlayerId,
                Nickname = s.Nickname,
                Score = s.Score,
            })],
            Questions = [.. game.Questions.Select(q => new GameRecordQuestion
            {
                Text = q.Text,
                CorrectOptionIndex = q.CorrectOptionIndex,
                Distribution = [.. q.Distribution],
            })],
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<GameHistoryEntry>> ListAsync(Guid hostId, CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);

        var games = await db.Games.AsNoTracking()
            .Where(g => g.HostId == hostId)
            .OrderByDescending(g => g.FinishedAt)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return [.. games.Select(g => new GameHistoryEntry(
            g.Id,
            g.QuizTitle,
            g.FinishedAt,
            g.PlayerCount,
            [.. g.Standings.Where(s => s.Rank <= 3).Select(s => new Standing(s.Rank, s.PlayerId, s.Nickname, s.Score))]))];
    }
}
