namespace Queasy.Domain.Games;

public sealed class Player
{
    internal Player(PlayerId id, string nickname)
    {
        Id = id;
        Nickname = nickname;
    }

    public PlayerId Id { get; }

    public string Nickname { get; }

    public int Score { get; private set; }

    internal void AddPoints(int points) => Score += points;
}
