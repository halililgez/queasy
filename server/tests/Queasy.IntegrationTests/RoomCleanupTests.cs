using Microsoft.Extensions.DependencyInjection;
using Queasy.Api.Hubs;
using Queasy.Application.Games;
using Queasy.Domain.Games;
using Queasy.IntegrationTests.Infrastructure;

namespace Queasy.IntegrationTests;

/// <summary>
/// The cleanup service runs on the server clock, so moving the clock forward is enough
/// to make it look for expired rooms.
/// </summary>
[Collection(GameClockGroup.Name)]
public class RoomCleanupTests(QueasyApiFactory factory)
{
    private static readonly TimeSpan Briefly = TimeSpan.FromMilliseconds(300);

    private IGameStore Store => factory.Services.GetRequiredService<IGameStore>();

    [Fact]
    public async Task Idle_lobby_is_cancelled_and_removed()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, _, _) = await game.JoinAsync("Ada");

        game.Advance(TimeSpan.FromMinutes(31).TotalSeconds);

        Assert.Equal(GameCancelReason.Idle, await ada.NextAsync<GameCancelReason>(nameof(IPlayerClient.GameCancelled)));
        Assert.Equal(GameCancelReason.Idle, await game.Host.NextAsync<GameCancelReason>(nameof(IHostClient.GameCancelled)));
        await WaitUntilRemovedAsync(game.RoomCode);
    }

    [Fact]
    public async Task Room_in_use_is_kept()
    {
        await using var game = await GameScenario.CreateAsync(factory);

        game.Advance(TimeSpan.FromMinutes(20).TotalSeconds);
        var (ada, _, _) = await game.JoinAsync("Ada");
        game.Advance(TimeSpan.FromMinutes(20).TotalSeconds);

        Assert.False(await ada.ReceivesAsync(nameof(IPlayerClient.GameCancelled), Briefly));
        Assert.NotNull(Store.Find(Code(game.RoomCode)));
    }

    [Fact]
    public async Task Ended_game_stays_for_a_while_then_is_removed()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, joined, _) = await game.JoinAsync("Ada");
        await game.Host.InvokeAsync(nameof(HostHub.CancelGame), game.RoomCode);
        await ada.NextAsync<GameCancelReason>(nameof(IPlayerClient.GameCancelled));

        // A player who reloads shortly after still finds the game and sees how it ended.
        game.Advance(TimeSpan.FromMinutes(5).TotalSeconds);
        await Task.Delay(Briefly, TestContext.Current.CancellationToken);
        var adaAgain = await game.ConnectPlayerAsync();
        var state = await adaAgain.InvokeAsync<PlayerGameState>(nameof(PlayerHub.Rejoin), game.RoomCode, joined.PlayerToken);
        Assert.Equal(GamePhase.Cancelled, state.Phase);

        game.Advance(TimeSpan.FromMinutes(6).TotalSeconds);
        await WaitUntilRemovedAsync(game.RoomCode);
    }

    private static RoomCode Code(string roomCode) =>
        RoomCode.TryParse(roomCode, out var code) ? code : throw new ArgumentException(roomCode, nameof(roomCode));

    private async Task WaitUntilRemovedAsync(string roomCode)
    {
        var code = Code(roomCode);
        for (var attempt = 0; attempt < 50 && Store.Find(code) is not null; attempt++)
        {
            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.Null(Store.Find(code));
    }
}
