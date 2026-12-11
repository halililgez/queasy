using Microsoft.AspNetCore.SignalR;
using Queasy.Application.Games;

namespace Queasy.Api.Hubs;

/// <summary>Delivers game messages over SignalR. The typed hub contexts return the client interfaces directly.</summary>
internal sealed class SignalRGameClients(
    IHubContext<HostHub, IHostClient> hostHub,
    IHubContext<PlayerHub, IPlayerClient> playerHub) : IGameClients
{
    public IHostClient Host(string connectionId) => hostHub.Clients.Client(connectionId);

    public IPlayerClient Player(string connectionId) => playerHub.Clients.Client(connectionId);

    public IPlayerClient Players(IReadOnlyList<string> connectionIds) => playerHub.Clients.Clients(connectionIds);
}
