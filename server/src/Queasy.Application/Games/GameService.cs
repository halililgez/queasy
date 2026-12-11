using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Queasy.Application.Quizzes;
using Queasy.Domain.Common;
using Queasy.Domain.Games;

namespace Queasy.Application.Games;

/// <summary>
/// Entry point for real-time game use cases: creates rooms and routes each call to the
/// right <see cref="GameRoom"/>. Hubs call this and nothing else.
/// </summary>
public sealed class GameService(
    IGameStore store,
    IQuizRepository quizzes,
    IGameClients clients,
    IGameHistory history,
    TimeProvider clock,
    IOptions<GameOptions> options,
    ILogger<GameRoom> roomLogger)
{
    private const int MaxRoomCodeAttempts = 20;

    public async Task<Result<GameCreated>> CreateAsync(
        Guid hostId, Guid quizId, string hostConnectionId, CancellationToken cancellationToken)
    {
        var quiz = await quizzes.FindAsync(quizId, cancellationToken);
        if (quiz is null || quiz.OwnerId != hostId)
        {
            return QuizErrors.NotFound;
        }

        var snapshot = quiz.ToSnapshot();

        for (var attempt = 0; attempt < MaxRoomCodeAttempts; attempt++)
        {
            var room = new GameRoom(
                RoomCode.Generate(), hostId, quizId, snapshot, hostConnectionId,
                clients, history, clock, options.Value, roomLogger);

            if (store.TryAdd(room))
            {
                return new GameCreated(room.Code.Value);
            }

            await room.DisposeAsync(); // The code is taken; try another.
        }

        throw new InvalidOperationException("Could not find a free room code.");
    }

    public Task<Result<HostGameState>> ConnectHostAsync(string roomCode, Guid hostId, string connectionId) =>
        WithRoomAsync(roomCode, room => room.ConnectHostAsync(hostId, connectionId));

    public Task<Result> StartAsync(string roomCode, Guid hostId) =>
        WithRoomAsync(roomCode, room => room.StartAsync(hostId));

    public Task<Result> NextAsync(string roomCode, Guid hostId) =>
        WithRoomAsync(roomCode, room => room.NextAsync(hostId));

    public Task<Result> CancelAsync(string roomCode, Guid hostId) =>
        WithRoomAsync(roomCode, room => room.CancelAsync(hostId));

    public Task HostDisconnectedAsync(string roomCode, string connectionId) =>
        FindRoom(roomCode)?.HostDisconnectedAsync(connectionId) ?? Task.CompletedTask;

    public Task<Result<PlayerJoined>> JoinAsync(string roomCode, string nickname, string connectionId) =>
        WithRoomAsync(roomCode, room => room.JoinAsync(nickname, connectionId));

    public Task<Result<PlayerGameState>> RejoinAsync(string roomCode, string playerToken, string connectionId) =>
        WithRoomAsync(roomCode, room => room.RejoinAsync(playerToken, connectionId));

    public Task<Result> SubmitAnswerAsync(string roomCode, string connectionId, int optionIndex) =>
        WithRoomAsync(roomCode, room => room.SubmitAnswerAsync(connectionId, optionIndex));

    public Task PlayerDisconnectedAsync(string roomCode, string connectionId) =>
        FindRoom(roomCode)?.PlayerDisconnectedAsync(connectionId) ?? Task.CompletedTask;

    private GameRoom? FindRoom(string roomCode) =>
        RoomCode.TryParse(roomCode, out var code) ? store.Find(code) : null;

    private async Task<Result<T>> WithRoomAsync<T>(string roomCode, Func<GameRoom, Task<Result<T>>> action) =>
        FindRoom(roomCode) is { } room ? await action(room) : RoomErrors.NotFound;

    private async Task<Result> WithRoomAsync(string roomCode, Func<GameRoom, Task<Result>> action) =>
        FindRoom(roomCode) is { } room ? await action(room) : RoomErrors.NotFound;
}
