using Microsoft.AspNetCore.SignalR;
using Queasy.Api.Http;
using Queasy.Application.Games;

namespace Queasy.Api.Hubs;

/// <summary>The host screen's connection. Thin by design: every call goes straight to <see cref="GameService"/>.</summary>
/// <remarks>Requires a logged-in host; see where the hub is mapped.</remarks>
public sealed class HostHub(GameService games) : Hub<IHostClient>
{
    private const string RoomKey = "room";

    private Guid HostId => Context.User!.GetHostId();

    public async Task<GameCreated> CreateGame(Guid quizId)
    {
        var created = (await games.CreateAsync(HostId, quizId, Context.ConnectionId, Context.ConnectionAborted)).OrThrow();
        Context.Items[RoomKey] = created.RoomCode;
        return created;
    }

    /// <summary>Reattaches the host after a reload or a dropped connection.</summary>
    public async Task<HostGameState> RejoinGame(string roomCode)
    {
        var state = (await games.ConnectHostAsync(roomCode, HostId, Context.ConnectionId)).OrThrow();
        Context.Items[RoomKey] = roomCode;
        return state;
    }

    public async Task StartGame(string roomCode) => (await games.StartAsync(roomCode, HostId)).OrThrow();

    public async Task Next(string roomCode) => (await games.NextAsync(roomCode, HostId)).OrThrow();

    public async Task CancelGame(string roomCode) => (await games.CancelAsync(roomCode, HostId)).OrThrow();

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (Context.Items.TryGetValue(RoomKey, out var room) && room is string roomCode)
        {
            await games.HostDisconnectedAsync(roomCode, Context.ConnectionId);
        }

        await base.OnDisconnectedAsync(exception);
    }
}
