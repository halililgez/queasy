using Queasy.Domain.Games;

namespace Queasy.Application.Games;

/// <summary>
/// Where running games live. The in-memory implementation keeps each room's state and
/// command loop in this process; a distributed one would route a room to a single node.
/// </summary>
public interface IGameStore
{
    bool TryAdd(GameRoom room);

    GameRoom? Find(RoomCode code);

    bool Remove(RoomCode code);

    IReadOnlyCollection<GameRoom> All { get; }
}
