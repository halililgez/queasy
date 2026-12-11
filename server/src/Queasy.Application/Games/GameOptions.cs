namespace Queasy.Application.Games;

public sealed class GameOptions
{
    public const string SectionName = "Games";

    /// <summary>How long a game waits for a disconnected host before it is cancelled.</summary>
    public TimeSpan HostReconnectGracePeriod { get; set; } = TimeSpan.FromSeconds(60);
}
