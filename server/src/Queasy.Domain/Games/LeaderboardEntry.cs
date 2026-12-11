namespace Queasy.Domain.Games;

/// <summary>Players with equal scores share a rank (1, 1, 3 …).</summary>
public sealed record LeaderboardEntry(int Rank, PlayerId PlayerId, string Nickname, int Score);
