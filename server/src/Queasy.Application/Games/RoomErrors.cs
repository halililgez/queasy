using Queasy.Domain.Common;

namespace Queasy.Application.Games;

/// <summary>Errors about reaching a room, as opposed to the game rules in GameErrors.</summary>
public static class RoomErrors
{
    public static readonly DomainError NotFound = new("room.not_found", "No game is running with this room code.");

    public static readonly DomainError NotHost = new("room.not_host", "Only the host of this game can do that.");

    public static readonly DomainError NotAPlayer = new("room.not_a_player", "This connection has not joined the game.");

    public static readonly DomainError InvalidPlayerToken = new("room.invalid_player_token", "The player token is not valid for this game.");

    public static readonly DomainError Closed = new("room.closed", "The game room has been closed.");
}
