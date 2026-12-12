namespace Queasy.Application.Games;

public sealed class GameOptions
{
    public const string SectionName = "Games";

    /// <summary>How long a game waits for a disconnected host before it is cancelled.</summary>
    public TimeSpan HostReconnectGracePeriod { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>A game nobody has touched for this long is cancelled and removed.</summary>
    public TimeSpan IdleRoomTimeout { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>How long a finished or cancelled game stays, so late reloads still see the result.</summary>
    public TimeSpan FinishedRoomRetention { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>How often expired games are looked for.</summary>
    public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromMinutes(1);
}
