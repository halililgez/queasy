namespace Queasy.Domain.Games;

public readonly record struct PlayerId(Guid Value)
{
    public static PlayerId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
