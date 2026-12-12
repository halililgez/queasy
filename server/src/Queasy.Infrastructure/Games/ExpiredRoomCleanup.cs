using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Queasy.Application.Games;
using Queasy.Domain.Games;

namespace Queasy.Infrastructure.Games;

/// <summary>
/// Removes games that are over or that nobody uses any more, so the in-memory store does not
/// grow for ever. Each room decides for itself, on its own loop, whether it has expired.
/// </summary>
/// <remarks>A store with its own expiry (Redis keys with a TTL) would make this service unnecessary.</remarks>
internal sealed partial class ExpiredRoomCleanup(
    IGameStore store,
    TimeProvider clock,
    IOptions<GameOptions> options,
    ILogger<ExpiredRoomCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.CleanupInterval, clock);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                await RemoveExpiredRoomsAsync();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // The app is shutting down.
        }
    }

    private async Task RemoveExpiredRoomsAsync()
    {
        foreach (var room in store.All)
        {
            try
            {
                if (await room.TryExpireAsync() && store.Remove(room.Code))
                {
                    await room.DisposeAsync();
                    LogRoomRemoved(room.Code);
                }
            }
            catch (ObjectDisposedException)
            {
                // The room was closed while we looked at it.
            }
            catch (Exception ex)
            {
                // One broken room must not stop the others from being cleaned up.
                LogCleanupFailed(ex, room.Code);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Removed game room {RoomCode}")]
    private partial void LogRoomRemoved(RoomCode roomCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not clean up game room {RoomCode}")]
    private partial void LogCleanupFailed(Exception exception, RoomCode roomCode);
}
