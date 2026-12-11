using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.AspNetCore.SignalR.Client;

namespace Queasy.IntegrationTests.Infrastructure;

/// <summary>
/// A hub connection that records every message the server pushes. Handlers are registered
/// for each method of <typeparamref name="TClient"/>, so tests use the same contract as the server.
/// </summary>
internal sealed class GameClient<TClient> : IAsyncDisposable
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
    private readonly ConcurrentDictionary<string, Channel<object?>> _inbox = new();

    public GameClient(HubConnection connection)
    {
        Connection = connection;

        foreach (var method in typeof(TClient).GetMethods())
        {
            var parameterTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();
            connection.On(method.Name, parameterTypes, (arguments, _) =>
            {
                Messages(method.Name).Writer.TryWrite(arguments.FirstOrDefault());
                return Task.CompletedTask;
            }, state: this);
        }
    }

    public HubConnection Connection { get; }

    public static async Task<GameClient<TClient>> ConnectAsync(HubConnection connection)
    {
        var client = new GameClient<TClient>(connection);
        await connection.StartAsync(TestContext.Current.CancellationToken);
        return client;
    }

    /// <summary>Waits for the next <paramref name="method"/> message.</summary>
    public async Task<T> NextAsync<T>(string method)
    {
        using var timeout = new CancellationTokenSource(Timeout);
        try
        {
            return (T)(await Messages(method).Reader.ReadAsync(timeout.Token))!;
        }
        catch (OperationCanceledException)
        {
            throw new TimeoutException($"No '{method}' message arrived within {Timeout.TotalSeconds}s.");
        }
    }

    /// <summary>True if a <paramref name="method"/> message arrives within a short wait.</summary>
    public async Task<bool> ReceivesAsync(string method, TimeSpan wait)
    {
        using var timeout = new CancellationTokenSource(wait);
        try
        {
            return await Messages(method).Reader.WaitToReadAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    public Task<T> InvokeAsync<T>(string method, params object?[] arguments) =>
        Connection.InvokeCoreAsync<T>(method, arguments, TestContext.Current.CancellationToken);

    public Task InvokeAsync(string method, params object?[] arguments) =>
        Connection.InvokeCoreAsync(method, arguments, TestContext.Current.CancellationToken);

    public ValueTask DisposeAsync() => Connection.DisposeAsync();

    private Channel<object?> Messages(string method) =>
        _inbox.GetOrAdd(method, _ => Channel.CreateUnbounded<object?>());
}
