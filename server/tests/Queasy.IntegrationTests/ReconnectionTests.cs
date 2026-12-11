using Queasy.Api.Hubs;
using Queasy.Application.Games;
using Queasy.Domain.Games;
using Queasy.IntegrationTests.Infrastructure;

namespace Queasy.IntegrationTests;

[Collection(GameClockGroup.Name)]
public class ReconnectionTests(QueasyApiFactory factory)
{
    private static readonly TimeSpan Briefly = TimeSpan.FromMilliseconds(300);

    [Fact]
    public async Task Player_who_reconnects_with_the_token_continues_as_the_same_player()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, adaJoined, _) = await game.JoinAsync("Ada");
        var (bob, _, _) = await game.JoinAsync("Bob");
        await game.StartAsync();
        await ada.NextAsync<QuestionView>(nameof(IPlayerClient.QuestionStarted));
        game.Advance(1);
        await game.AnswerAsync(ada, 0);

        // Ada's phone locks: the connection drops, then a new one comes back with the stored token.
        await ada.DisposeAsync();
        var adaAgain = await game.ConnectPlayerAsync();
        var state = await adaAgain.InvokeAsync<PlayerGameState>(nameof(PlayerHub.Rejoin), game.RoomCode, adaJoined.PlayerToken);

        Assert.Equal(GamePhase.Question, state.Phase);
        Assert.Equal(adaJoined.PlayerId, state.PlayerId);
        Assert.True(state.HasAnswered);
        Assert.NotNull(state.Question);

        await game.AnswerAsync(bob, 2);
        var result = await adaAgain.NextAsync<PlayerResult>(nameof(IPlayerClient.QuestionClosed));
        Assert.True(result.IsCorrect);
        Assert.Equal(1, result.Rank);
    }

    [Fact]
    public async Task Lobby_shows_players_dropping_out_and_coming_back()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, joined, _) = await game.JoinAsync("Ada");

        await ada.DisposeAsync();
        var away = await game.Host.NextAsync<LobbyState>(nameof(IHostClient.LobbyUpdated));
        Assert.False(Assert.Single(away.Players).IsConnected);

        var adaAgain = await game.ConnectPlayerAsync();
        await adaAgain.InvokeAsync<PlayerGameState>(nameof(PlayerHub.Rejoin), game.RoomCode, joined.PlayerToken);
        var back = await game.Host.NextAsync<LobbyState>(nameof(IHostClient.LobbyUpdated));
        Assert.True(Assert.Single(back.Players).IsConnected);
    }

    [Fact]
    public async Task Unknown_player_token_is_rejected()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var player = await game.ConnectPlayerAsync();

        var error = await Assert.ThrowsAsync<Microsoft.AspNetCore.SignalR.HubException>(
            () => player.InvokeAsync<PlayerGameState>(nameof(PlayerHub.Rejoin), game.RoomCode, "not-a-token"));

        Assert.EndsWith(RoomErrors.InvalidPlayerToken.Code, error.Message);
    }

    [Fact]
    public async Task Game_is_cancelled_when_the_host_does_not_come_back_in_time()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, _, _) = await game.JoinAsync("Ada");

        await game.Host.DisposeAsync();
        Assert.False(await ada.NextAsync<bool>(nameof(IPlayerClient.HostConnectionChanged)));

        game.Advance(60);

        Assert.Equal(GameCancelReason.HostLeft, await ada.NextAsync<GameCancelReason>(nameof(IPlayerClient.GameCancelled)));
    }

    [Fact]
    public async Task Host_who_returns_within_the_grace_period_keeps_the_game()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, _, _) = await game.JoinAsync("Ada");

        await game.Host.DisposeAsync();
        await ada.NextAsync<bool>(nameof(IPlayerClient.HostConnectionChanged));
        game.Advance(30);

        var host = await game.ReconnectHostAsync();
        var state = await host.InvokeAsync<HostGameState>(nameof(HostHub.RejoinGame), game.RoomCode);
        Assert.Equal(GamePhase.Lobby, state.Phase);
        Assert.Equal("Ada", Assert.Single(state.Lobby.Players).Nickname);
        Assert.True(await ada.NextAsync<bool>(nameof(IPlayerClient.HostConnectionChanged)));

        game.Advance(60);
        Assert.False(await ada.ReceivesAsync(nameof(IPlayerClient.GameCancelled), Briefly));

        await host.InvokeAsync(nameof(HostHub.StartGame), game.RoomCode);
        Assert.Equal(0, (await ada.NextAsync<QuestionView>(nameof(IPlayerClient.QuestionStarted))).Index);
    }
}
