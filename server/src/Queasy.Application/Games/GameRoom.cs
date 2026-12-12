using System.Security.Cryptography;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Queasy.Domain.Common;
using Queasy.Domain.Games;
using Queasy.Domain.Quizzes;

namespace Queasy.Application.Games;

/// <summary>
/// One running game: the domain <see cref="Game"/>, who is connected to it, and a
/// single command loop that every change goes through.
/// </summary>
/// <remarks>
/// Hub calls, answer submissions and timers never touch the game directly. They post a
/// command to an unbounded channel that one loop drains in order, so a room is effectively
/// single-threaded: no locks, no races between "last answer" and "time is up", and the
/// messages clients receive are in the order things happened. Rooms do not share state, so
/// many rooms still run in parallel.
/// </remarks>
public sealed partial class GameRoom : IAsyncDisposable
{
    private readonly Game _game;
    private readonly IGameClients _clients;
    private readonly IGameHistory _history;
    private readonly TimeProvider _clock;
    private readonly GameOptions _options;
    private readonly ILogger<GameRoom> _logger;

    private readonly Channel<Func<Task>> _inbox =
        Channel.CreateUnbounded<Func<Task>>(new UnboundedChannelOptions { SingleReader = true });
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Task _loop;

    private readonly Dictionary<string, PlayerId> _playersByToken = new(StringComparer.Ordinal);
    private readonly Dictionary<PlayerId, string> _connectionsByPlayer = [];
    private string? _hostConnectionId;
    private long _hostDisconnection;
    private DateTimeOffset _startedAt;
    private DateTimeOffset _lastActivityAt;
    private DateTimeOffset? _endedAt;

    public GameRoom(
        RoomCode code,
        Guid hostId,
        Guid quizId,
        QuizSnapshot quiz,
        string hostConnectionId,
        IGameClients clients,
        IGameHistory history,
        TimeProvider clock,
        GameOptions options,
        ILogger<GameRoom> logger)
    {
        _game = new Game(code, quiz);
        HostId = hostId;
        QuizId = quizId;
        _hostConnectionId = hostConnectionId;
        _clients = clients;
        _history = history;
        _clock = clock;
        _options = options;
        _logger = logger;
        _lastActivityAt = clock.GetUtcNow();

        _loop = Task.Run(ProcessAsync);
    }

    public RoomCode Code => _game.RoomCode;

    public Guid HostId { get; }

    public Guid QuizId { get; }

    private DateTimeOffset Now => _clock.GetUtcNow();

    private IHostClient? Host => _hostConnectionId is null ? null : _clients.Host(_hostConnectionId);

    // ---- Player commands ----------------------------------------------------------------

    public Task<Result<PlayerJoined>> JoinAsync(string nickname, string connectionId) =>
        EnqueueAsync<Result<PlayerJoined>>(async () =>
        {
            var joined = _game.Join(nickname);
            if (joined.IsFailure)
            {
                return joined.Error;
            }

            var player = joined.Value;
            var token = CreatePlayerToken();
            _playersByToken[token] = player.Id;
            _connectionsByPlayer[player.Id] = connectionId;

            await NotifyLobbyAsync();
            return new PlayerJoined(player.Id.Value, player.Nickname, token, _game.Quiz.Title);
        });

    /// <summary>Attaches a new connection to an existing player, e.g. after a page reload.</summary>
    public Task<Result<PlayerGameState>> RejoinAsync(string playerToken, string connectionId) =>
        EnqueueAsync<Result<PlayerGameState>>(async () =>
        {
            if (!_playersByToken.TryGetValue(playerToken, out var playerId))
            {
                return RoomErrors.InvalidPlayerToken;
            }

            var wasConnected = _connectionsByPlayer.ContainsKey(playerId);
            _connectionsByPlayer[playerId] = connectionId;

            if (!wasConnected && _game.Phase == GamePhase.Lobby)
            {
                await NotifyLobbyAsync();
            }

            return PlayerState(playerId);
        });

    public Task PlayerDisconnectedAsync(string connectionId) =>
        EnqueueAsync(async () =>
        {
            if (FindPlayer(connectionId) is not { } playerId)
            {
                return false;
            }

            _connectionsByPlayer.Remove(playerId);

            if (_game.Phase == GamePhase.Lobby)
            {
                await NotifyLobbyAsync();
            }

            return true;
        });

    public Task<Result> SubmitAnswerAsync(string connectionId, int optionIndex) =>
        EnqueueAsync<Result>(async () =>
        {
            if (FindPlayer(connectionId) is not { } playerId)
            {
                return RoomErrors.NotAPlayer;
            }

            var answer = _game.SubmitAnswer(playerId, optionIndex, Now);
            if (answer.IsFailure)
            {
                return answer.Error;
            }

            await (Host?.AnswerProgressUpdated(Progress()) ?? Task.CompletedTask);

            if (_game.HaveAllPlayersAnswered)
            {
                await CloseQuestionAsync();
            }

            return Result.Success();
        });

    // ---- Host commands ------------------------------------------------------------------

    /// <summary>Attaches a (new) host connection and returns the state to redraw the host screen.</summary>
    public Task<Result<HostGameState>> ConnectHostAsync(Guid hostId, string connectionId) =>
        EnqueueAsync<Result<HostGameState>>(async () =>
        {
            if (hostId != HostId)
            {
                return RoomErrors.NotHost;
            }

            var wasDisconnected = _hostConnectionId is null;
            _hostConnectionId = connectionId;
            _hostDisconnection++; // Invalidates a pending grace-period timeout.

            if (wasDisconnected && !_game.IsOver)
            {
                await (AllPlayers()?.HostConnectionChanged(true) ?? Task.CompletedTask);
            }

            return HostState();
        });

    public Task HostDisconnectedAsync(string connectionId) =>
        EnqueueAsync(async () =>
        {
            if (connectionId != _hostConnectionId)
            {
                return false; // An older connection of a host that has already reconnected.
            }

            _hostConnectionId = null;
            if (_game.IsOver)
            {
                return false;
            }

            var disconnection = ++_hostDisconnection;
            await (AllPlayers()?.HostConnectionChanged(false) ?? Task.CompletedTask);

            Schedule(_options.HostReconnectGracePeriod, async () =>
            {
                if (_hostDisconnection == disconnection && _hostConnectionId is null && !_game.IsOver)
                {
                    LogHostDidNotReturn(Code);
                    _game.Cancel();
                    await NotifyCancelledAsync(GameCancelReason.HostLeft);
                }
            });

            return true;
        });

    public Task<Result> StartAsync(Guid hostId) =>
        EnqueueAsync<Result>(async () =>
        {
            if (hostId != HostId)
            {
                return RoomErrors.NotHost;
            }

            var started = _game.Start(Now);
            if (started.IsFailure)
            {
                return started;
            }

            _startedAt = Now;
            await OpenQuestionAsync();
            return Result.Success();
        });

    /// <summary>The host's "Next" button: reveal → leaderboard → next question or the end.</summary>
    public Task<Result> NextAsync(Guid hostId) =>
        EnqueueAsync<Result>(async () =>
        {
            if (hostId != HostId)
            {
                return RoomErrors.NotHost;
            }

            switch (_game.Phase)
            {
                case GamePhase.Reveal:
                    _game.ShowLeaderboard();
                    await NotifyLeaderboardAsync();
                    return Result.Success();

                case GamePhase.Leaderboard:
                    _game.Advance(Now);
                    await (_game.Phase == GamePhase.Finished ? FinishAsync() : OpenQuestionAsync());
                    return Result.Success();

                default:
                    return GameErrors.WrongPhase(_game.Phase, "advance");
            }
        });

    public Task<Result> CancelAsync(Guid hostId) =>
        EnqueueAsync<Result>(async () =>
        {
            if (hostId != HostId)
            {
                return RoomErrors.NotHost;
            }

            var cancelled = _game.Cancel();
            if (cancelled.IsSuccess)
            {
                await NotifyCancelledAsync(GameCancelReason.HostCancelled);
            }

            return cancelled;
        });

    // ---- Housekeeping -------------------------------------------------------------------

    /// <summary>
    /// Says whether this room can be removed: it ended longer ago than the retention period, or
    /// nothing has happened in it for longer than the idle timeout. An idle game is cancelled first,
    /// so everyone still looking at it is told why it went away.
    /// </summary>
    public Task<bool> TryExpireAsync() =>
        EnqueueAsync(async () =>
        {
            if (_endedAt is { } endedAt)
            {
                return Now - endedAt >= _options.FinishedRoomRetention;
            }

            if (Now - _lastActivityAt < _options.IdleRoomTimeout)
            {
                return false;
            }

            LogRoomIdle(Code);
            _game.Cancel();
            await NotifyCancelledAsync(GameCancelReason.Idle);
            return true;
        }, isActivity: false);

    public async ValueTask DisposeAsync()
    {
        await _lifetime.CancelAsync();
        _inbox.Writer.TryComplete();
        await _loop;
        _lifetime.Dispose();
    }

    // ---- Game flow ----------------------------------------------------------------------

    private async Task OpenQuestionAsync()
    {
        var question = QuestionView();
        await (Host?.QuestionStarted(question) ?? Task.CompletedTask);
        await (AllPlayers()?.QuestionStarted(question) ?? Task.CompletedTask);

        ScheduleQuestionClose();
    }

    private void ScheduleQuestionClose()
    {
        var index = _game.CurrentQuestionIndex;

        Schedule(_game.QuestionDeadline!.Value - Now, async () =>
        {
            if (_game.Phase == GamePhase.Question && _game.CurrentQuestionIndex == index)
            {
                await CloseQuestionAsync();
            }
        });
    }

    private async Task CloseQuestionAsync()
    {
        if (_game.CloseQuestion(Now).IsFailure)
        {
            // The timer fired a moment before the deadline: try again when it has passed.
            ScheduleQuestionClose();
            return;
        }

        var question = _game.CurrentQuestion!;
        await (Host?.QuestionClosed(new QuestionResult(
            _game.CurrentQuestionIndex, question.CorrectOptionIndex, _game.GetAnswerDistribution())) ?? Task.CompletedTask);

        foreach (var (playerId, connectionId) in _connectionsByPlayer)
        {
            await _clients.Player(connectionId).QuestionClosed(PlayerResult(playerId));
        }
    }

    private async Task NotifyLeaderboardAsync()
    {
        await (Host?.LeaderboardShown(Leaderboard()) ?? Task.CompletedTask);

        foreach (var (playerId, connectionId) in _connectionsByPlayer)
        {
            await _clients.Player(connectionId).LeaderboardShown(StandingOf(playerId));
        }
    }

    private async Task FinishAsync()
    {
        await (Host?.GameFinished(Leaderboard()) ?? Task.CompletedTask);

        var podium = Podium();
        foreach (var (playerId, connectionId) in _connectionsByPlayer)
        {
            await _clients.Player(connectionId).GameFinished(new PlayerFinalResult(StandingOf(playerId), podium));
        }

        try
        {
            await _history.SaveAsync(FinishedGame(), _lifetime.Token);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Losing the history entry must not break the game the players just finished.
            LogHistorySaveFailed(ex, Code);
        }
    }

    private async Task NotifyCancelledAsync(GameCancelReason reason)
    {
        await (Host?.GameCancelled(reason) ?? Task.CompletedTask);
        await (AllPlayers()?.GameCancelled(reason) ?? Task.CompletedTask);
    }

    private Task NotifyLobbyAsync() => Host?.LobbyUpdated(Lobby()) ?? Task.CompletedTask;

    // ---- Views --------------------------------------------------------------------------

    private LobbyState Lobby() => new(
        Code.Value,
        _game.Quiz.Title,
        [.. _game.Players.Select(p => new PlayerInfo(p.Id.Value, p.Nickname, _connectionsByPlayer.ContainsKey(p.Id)))]);

    private QuestionView QuestionView()
    {
        var question = _game.CurrentQuestion!;
        var remaining = _game.QuestionDeadline!.Value - Now;

        return new QuestionView(
            _game.CurrentQuestionIndex,
            _game.Quiz.Questions.Count,
            question.Text,
            question.Options,
            (int)question.TimeLimit.TotalSeconds,
            (int)Math.Max(0, remaining.TotalMilliseconds));
    }

    private AnswerProgress Progress() =>
        new(_game.Answers.Count(a => a.QuestionIndex == _game.CurrentQuestionIndex), _game.Players.Count);

    private LeaderboardView Leaderboard() => new(Standings());

    private List<Standing> Standings() =>
        [.. _game.GetLeaderboard().Select(e => new Standing(e.Rank, e.PlayerId.Value, e.Nickname, e.Score))];

    private List<Standing> Podium() => [.. Standings().Where(s => s.Rank <= 3)];

    private PlayerStanding StandingOf(PlayerId playerId)
    {
        var entry = _game.GetLeaderboard().Single(e => e.PlayerId == playerId);
        return new PlayerStanding(entry.Rank, entry.Score, _game.Players.Count);
    }

    private PlayerResult PlayerResult(PlayerId playerId)
    {
        var answer = _game.Answers.FirstOrDefault(a => a.PlayerId == playerId && a.QuestionIndex == _game.CurrentQuestionIndex);
        var standing = StandingOf(playerId);

        return new PlayerResult(
            _game.CurrentQuestionIndex,
            _game.CurrentQuestion!.CorrectOptionIndex,
            answer?.OptionIndex,
            answer?.IsCorrect ?? false,
            answer?.Points ?? 0,
            standing.Score,
            standing.Rank,
            standing.TotalPlayers);
    }

    private PlayerGameState PlayerState(PlayerId playerId)
    {
        var player = _game.FindPlayer(playerId)!;
        var inQuestion = _game.Phase == GamePhase.Question;
        var afterQuestion = _game.Phase is GamePhase.Reveal or GamePhase.Leaderboard or GamePhase.Finished;

        return new PlayerGameState(
            _game.Phase,
            playerId.Value,
            player.Nickname,
            _game.Quiz.Title,
            inQuestion ? QuestionView() : null,
            _game.Answers.Any(a => a.PlayerId == playerId && a.QuestionIndex == _game.CurrentQuestionIndex),
            afterQuestion ? PlayerResult(playerId) : null,
            StandingOf(playerId),
            _game.Phase == GamePhase.Finished ? Podium() : null);
    }

    private HostGameState HostState()
    {
        var phase = _game.Phase;
        var question = _game.CurrentQuestion;

        return new HostGameState(
            phase,
            Lobby(),
            phase == GamePhase.Question ? QuestionView() : null,
            phase == GamePhase.Question ? Progress() : null,
            phase == GamePhase.Reveal
                ? new QuestionResult(_game.CurrentQuestionIndex, question!.CorrectOptionIndex, _game.GetAnswerDistribution())
                : null,
            phase is GamePhase.Leaderboard or GamePhase.Finished ? Leaderboard() : null);
    }

    private FinishedGame FinishedGame() => new(
        Guid.CreateVersion7(Now),
        HostId,
        QuizId,
        _game.Quiz.Title,
        _startedAt,
        Now,
        Standings(),
        [.. _game.Quiz.Questions.Select((question, index) =>
        {
            var distribution = new int[question.Options.Count];
            foreach (var answer in _game.Answers.Where(a => a.QuestionIndex == index))
            {
                distribution[answer.OptionIndex]++;
            }

            return new FinishedQuestion(question.Text, question.CorrectOptionIndex, distribution);
        })]);

    // ---- Plumbing -----------------------------------------------------------------------

    private IPlayerClient? AllPlayers() =>
        _connectionsByPlayer.Count == 0 ? null : _clients.Players([.. _connectionsByPlayer.Values]);

    private PlayerId? FindPlayer(string connectionId)
    {
        foreach (var (playerId, connection) in _connectionsByPlayer)
        {
            if (connection == connectionId)
            {
                return playerId;
            }
        }

        return null;
    }

    private static string CreatePlayerToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <param name="command">The work, run on the room's loop.</param>
    /// <param name="isActivity">Whether the command keeps the room alive; housekeeping checks do not.</param>
    private Task<T> EnqueueAsync<T>(Func<Task<T>> command, bool isActivity = true)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);

        var accepted = _inbox.Writer.TryWrite(async () =>
        {
            if (isActivity)
            {
                _lastActivityAt = Now;
            }

            try
            {
                completion.SetResult(await command());
            }
            catch (Exception ex)
            {
                LogCommandFailed(ex, Code);
                completion.SetException(ex);
            }

            if (_game.IsOver)
            {
                _endedAt ??= Now;
            }
        });

        if (!accepted)
        {
            completion.SetException(new ObjectDisposedException(nameof(GameRoom)));
        }

        return completion.Task;
    }

    /// <summary>Runs <paramref name="work"/> through the loop after <paramref name="delay"/> on the room's clock.</summary>
    private void Schedule(TimeSpan delay, Func<Task> work) => _ = ScheduleAsync(delay, work);

    private async Task ScheduleAsync(TimeSpan delay, Func<Task> work)
    {
        try
        {
            await Task.Delay(delay < TimeSpan.Zero ? TimeSpan.Zero : delay, _clock, _lifetime.Token);
            await EnqueueAsync(async () =>
            {
                await work();
                return true;
            });
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException)
        {
            // The room was closed while waiting.
        }
        catch (Exception)
        {
            // Already logged by the command loop; a failed timer must not crash the process.
        }
    }

    private async Task ProcessAsync()
    {
        await foreach (var command in _inbox.Reader.ReadAllAsync())
        {
            await command();
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "A command failed in game room {RoomCode}")]
    private partial void LogCommandFailed(Exception exception, RoomCode roomCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "Could not save the results of game room {RoomCode}")]
    private partial void LogHistorySaveFailed(Exception exception, RoomCode roomCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "The host of game room {RoomCode} did not return; the game is cancelled")]
    private partial void LogHostDidNotReturn(RoomCode roomCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "Game room {RoomCode} was idle for too long; the game is cancelled")]
    private partial void LogRoomIdle(RoomCode roomCode);
}
