using Microsoft.AspNetCore.SignalR;
using Queasy.Application.Games;

namespace Queasy.Api.Hubs;

/// <summary>A player's connection. Players have no account: they are known by their connection or player token.</summary>
public sealed class PlayerHub(GameService games) : Hub<IPlayerClient>
{
    private const string RoomKey = "room";

    public async Task<PlayerJoined> Join(string roomCode, string nickname)
    {
        var joined = (await games.JoinAsync(roomCode, nickname, Context.ConnectionId)).OrThrow();
        Context.Items[RoomKey] = roomCode;
        return joined;
    }

    /// <summary>Returns to the same player with the token received when joining.</summary>
    public async Task<PlayerGameState> Rejoin(string roomCode, string playerToken)
    {
        var state = (await games.RejoinAsync(roomCode, playerToken, Context.ConnectionId)).OrThrow();
        Context.Items[RoomKey] = roomCode;
        return state;
    }

    public async Task SubmitAnswer(string roomCode, int optionIndex) =>
        (await games.SubmitAnswerAsync(roomCode, Context.ConnectionId, optionIndex)).OrThrow();

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(RoomKey, out var room) && room is string roomCode)
        {
            await games.PlayerDisconnectedAsync(roomCode, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
