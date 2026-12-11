using System.Net.Http.Json;
using Queasy.Api.Hubs;
using Queasy.Application.Games;
using Queasy.Application.Quizzes;

namespace Queasy.IntegrationTests.Infrastructure;

/// <summary>A host with a quiz and an open room, plus helpers to bring players in.</summary>
internal sealed class GameScenario : IAsyncDisposable
{
    public static readonly QuizInput Quiz = new("Science",
    [
        new QuestionInput("Largest planet?", ["Jupiter", "Mars", "Venus"], CorrectOptionIndex: 0, TimeLimitSeconds: 20),
        new QuestionInput("Is the Sun a star?", ["No", "Yes"], CorrectOptionIndex: 1, TimeLimitSeconds: 10),
    ]);

    private readonly List<IAsyncDisposable> _connections = [];

    private GameScenario(QueasyApiFactory factory, HostSession session, GameClient<IHostClient> host, string roomCode)
    {
        Factory = factory;
        Session = session;
        Host = host;
        RoomCode = roomCode;
        _connections.Add(host);
    }

    public QueasyApiFactory Factory { get; }

    public HostSession Session { get; }

    public GameClient<IHostClient> Host { get; }

    public string RoomCode { get; }

    public static async Task<GameScenario> CreateAsync(QueasyApiFactory factory)
    {
        var session = await HostClient.CreateSessionAsync(factory);
        var created = await session.Http.PostAsJsonAsync("/api/quizzes", Quiz, TestContext.Current.CancellationToken);
        var quiz = (await created.Content.ReadFromJsonAsync<QuizDetails>(TestContext.Current.CancellationToken))!;

        var host = await ConnectHostAsync(factory, session);
        var game = await host.InvokeAsync<GameCreated>(nameof(HostHub.CreateGame), quiz.Id);

        return new GameScenario(factory, session, host, game.RoomCode);
    }

    public static Task<GameClient<IHostClient>> ConnectHostAsync(QueasyApiFactory factory, HostSession session) =>
        GameClient<IHostClient>.ConnectAsync(factory.CreateHubConnection("/hubs/host", session.AccessToken));

    public async Task<GameClient<IHostClient>> ReconnectHostAsync()
    {
        var host = await ConnectHostAsync(Factory, Session);
        _connections.Add(host);
        return host;
    }

    public async Task<GameClient<IPlayerClient>> ConnectPlayerAsync()
    {
        var player = await GameClient<IPlayerClient>.ConnectAsync(Factory.CreateHubConnection("/hubs/player"));
        _connections.Add(player);
        return player;
    }

    /// <summary>Joins a new player and consumes the lobby update it causes on the host screen.</summary>
    public async Task<(GameClient<IPlayerClient> Client, PlayerJoined Joined, LobbyState Lobby)> JoinAsync(string nickname)
    {
        var player = await ConnectPlayerAsync();
        var joined = await player.InvokeAsync<PlayerJoined>(nameof(PlayerHub.Join), RoomCode, nickname);
        var lobby = await Host.NextAsync<LobbyState>(nameof(IHostClient.LobbyUpdated));

        return (player, joined, lobby);
    }

    public Task StartAsync() => Host.InvokeAsync(nameof(HostHub.StartGame), RoomCode);

    public Task NextAsync() => Host.InvokeAsync(nameof(HostHub.Next), RoomCode);

    public Task AnswerAsync(GameClient<IPlayerClient> player, int option) =>
        player.InvokeAsync(nameof(PlayerHub.SubmitAnswer), RoomCode, option);

    public void Advance(double seconds) => Factory.Clock.Advance(TimeSpan.FromSeconds(seconds));

    public async ValueTask DisposeAsync()
    {
        foreach (var connection in _connections)
        {
            await connection.DisposeAsync();
        }

        Session.Dispose();
    }
}

/// <summary>
/// Game tests move the server clock, which every test shares, so they run on their own,
/// after the parallel tests and one at a time.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class GameClockGroup
{
    public const string Name = "Game clock";
}
