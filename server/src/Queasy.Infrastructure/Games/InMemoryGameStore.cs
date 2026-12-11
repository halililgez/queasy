using System.Collections.Concurrent;
using Queasy.Application.Games;
using Queasy.Domain.Games;

namespace Queasy.Infrastructure.Games;

/// <summary>Keeps running games in this process. Each room serializes its own commands.</summary>
internal sealed class InMemoryGameStore : IGameStore
{
    private readonly ConcurrentDictionary<RoomCode, GameRoom> _rooms = new();

    public IReadOnlyCollection<GameRoom> All => [.. _rooms.Values];

    public bool TryAdd(GameRoom room) => _rooms.TryAdd(room.Code, room);

    public GameRoom? Find(RoomCode code) => _rooms.GetValueOrDefault(code);

    public bool Remove(RoomCode code) => _rooms.TryRemove(code, out _);
}
