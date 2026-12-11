namespace Queasy.Infrastructure.Persistence;

/// <summary>A finished game as stored. Standings and questions are kept as written, in jsonb.</summary>
internal sealed class GameRecord
{
    public Guid Id { get; set; }

    public Guid HostId { get; set; }

    /// <summary>Not a foreign key: the quiz may be deleted later, the history stays.</summary>
    public Guid QuizId { get; set; }

    public string QuizTitle { get; set; } = string.Empty;

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset FinishedAt { get; set; }

    public int PlayerCount { get; set; }

    public List<GameRecordStanding> Standings { get; set; } = [];

    public List<GameRecordQuestion> Questions { get; set; } = [];
}

internal sealed class GameRecordStanding
{
    public int Rank { get; set; }

    public Guid PlayerId { get; set; }

    public string Nickname { get; set; } = string.Empty;

    public int Score { get; set; }
}

internal sealed class GameRecordQuestion
{
    public string Text { get; set; } = string.Empty;

    public int CorrectOptionIndex { get; set; }

    public List<int> Distribution { get; set; } = [];
}
