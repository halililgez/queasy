using System.Net.Http.Json;
using Microsoft.AspNetCore.SignalR;
using Queasy.Api.Hubs;
using Queasy.Application.Games;
using Queasy.Domain.Games;
using Queasy.IntegrationTests.Infrastructure;

namespace Queasy.IntegrationTests;

[Collection(GameClockGroup.Name)]
public class GamePlayTests(QueasyApiFactory factory)
{
    private const string QuestionStarted = nameof(IHostClient.QuestionStarted);
    private const string QuestionClosed = nameof(IHostClient.QuestionClosed);
    private const string LeaderboardShown = nameof(IHostClient.LeaderboardShown);
    private const string GameFinished = nameof(IHostClient.GameFinished);

    [Fact]
    public async Task Host_and_three_players_play_a_whole_game()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, _, _) = await game.JoinAsync("Ada");
        var (bob, _, _) = await game.JoinAsync("Bob");
        var (cem, _, lobby) = await game.JoinAsync("Cem");

        Assert.Equal(["Ada", "Bob", "Cem"], lobby.Players.Select(p => p.Nickname));
        Assert.All(lobby.Players, p => Assert.True(p.IsConnected));

        // Question 1: Jupiter (0) is correct, 20 seconds.
        await game.StartAsync();
        var hostQuestion = await game.Host.NextAsync<QuestionView>(QuestionStarted);
        var playerQuestion = await ada.NextAsync<QuestionView>(QuestionStarted);
        Assert.Equal(0, hostQuestion.Index);
        Assert.Equal(["Jupiter", "Mars", "Venus"], playerQuestion.Options);
        Assert.InRange(playerQuestion.RemainingMilliseconds, 19_900, 20_000);
        await bob.NextAsync<QuestionView>(QuestionStarted);
        await cem.NextAsync<QuestionView>(QuestionStarted);

        game.Advance(2);
        await game.AnswerAsync(ada, 0);
        Assert.Equal(new AnswerProgress(1, 3), await game.Host.NextAsync<AnswerProgress>(nameof(IHostClient.AnswerProgressUpdated)));
        game.Advance(3);
        await game.AnswerAsync(bob, 1);
        game.Advance(5);
        await game.AnswerAsync(cem, 0);

        // The last answer closes the question at once, long before the deadline.
        var result = await game.Host.NextAsync<QuestionResult>(QuestionClosed);
        Assert.Equal(0, result.CorrectOptionIndex);
        Assert.Equal([2, 1, 0], result.Distribution);

        var adaResult = await ada.NextAsync<PlayerResult>(QuestionClosed);
        var bobResult = await bob.NextAsync<PlayerResult>(QuestionClosed);
        var cemResult = await cem.NextAsync<PlayerResult>(QuestionClosed);
        Assert.True(adaResult.IsCorrect);
        Assert.InRange(adaResult.Points, 945, 950);   // ~2 s of 20
        Assert.False(bobResult.IsCorrect);
        Assert.Equal(0, bobResult.Points);
        Assert.Equal(1, bobResult.ChosenOptionIndex);
        Assert.InRange(cemResult.Points, 745, 750);   // ~10 s of 20
        Assert.Equal((1, 2, 3), (adaResult.Rank, cemResult.Rank, bobResult.Rank));

        await game.NextAsync();
        var leaderboard = await game.Host.NextAsync<LeaderboardView>(LeaderboardShown);
        Assert.Equal(["Ada", "Cem", "Bob"], leaderboard.Standings.Select(s => s.Nickname));
        Assert.Equal(new PlayerStanding(3, 0, 3), await bob.NextAsync<PlayerStanding>(LeaderboardShown));

        // Question 2: "Yes" (1) is correct, 10 seconds. Cem never answers, so time runs out.
        await game.NextAsync();
        Assert.Equal(1, (await game.Host.NextAsync<QuestionView>(QuestionStarted)).Index);
        await bob.NextAsync<QuestionView>(QuestionStarted);
        await game.AnswerAsync(bob, 1);
        await game.AnswerAsync(ada, 0);
        game.Advance(10);

        Assert.Equal([1, 1], (await game.Host.NextAsync<QuestionResult>(QuestionClosed)).Distribution);
        Assert.Null((await cem.NextAsync<PlayerResult>(QuestionClosed)).ChosenOptionIndex);

        await game.NextAsync();
        await game.Host.NextAsync<LeaderboardView>(LeaderboardShown);
        await game.NextAsync();

        var final = await game.Host.NextAsync<LeaderboardView>(GameFinished);
        Assert.Equal(["Bob", "Ada", "Cem"], final.Standings.Select(s => s.Nickname));
        var bobFinal = await bob.NextAsync<PlayerFinalResult>(GameFinished);
        Assert.Equal(1, bobFinal.Standing.Rank);
        Assert.Equal(3, bobFinal.Podium.Count);

        var history = await WaitForHistoryAsync(game.Session.Http);
        var entry = Assert.Single(history);
        Assert.Equal("Science", entry.QuizTitle);
        Assert.Equal(3, entry.PlayerCount);
        Assert.Equal("Bob", entry.Podium[0].Nickname);
    }

    [Fact]
    public async Task Question_closes_when_time_runs_out_and_later_answers_are_rejected()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, _, _) = await game.JoinAsync("Ada");
        await game.StartAsync();
        await ada.NextAsync<QuestionView>(QuestionStarted);

        game.Advance(20);

        Assert.Equal([0, 0, 0], (await game.Host.NextAsync<QuestionResult>(QuestionClosed)).Distribution);
        var result = await ada.NextAsync<PlayerResult>(QuestionClosed);
        Assert.Null(result.ChosenOptionIndex);
        Assert.Equal(0, result.Points);

        var late = await Assert.ThrowsAsync<HubException>(() => game.AnswerAsync(ada, 0));
        Assert.EndsWith(GameErrors.WrongPhase(GamePhase.Reveal, "answer").Code, late.Message);
    }

    [Fact]
    public async Task A_player_can_answer_a_question_only_once()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var (ada, _, _) = await game.JoinAsync("Ada");
        await game.JoinAsync("Bob");
        await game.StartAsync();
        await ada.NextAsync<QuestionView>(QuestionStarted);

        await game.AnswerAsync(ada, 1);
        var again = await Assert.ThrowsAsync<HubException>(() => game.AnswerAsync(ada, 0));

        Assert.EndsWith(GameErrors.AlreadyAnswered.Code, again.Message);
    }

    [Fact]
    public async Task Nickname_must_be_unique_in_the_room()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        await game.JoinAsync("Ada");
        var other = await game.ConnectPlayerAsync();

        var error = await Assert.ThrowsAsync<HubException>(
            () => other.InvokeAsync<PlayerJoined>(nameof(PlayerHub.Join), game.RoomCode, "ADA"));

        Assert.EndsWith(GameErrors.NicknameTaken.Code, error.Message);
    }

    [Fact]
    public async Task Unknown_room_code_is_reported()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        var player = await game.ConnectPlayerAsync();
        var unknown = game.RoomCode == "000000" ? "000001" : "000000";

        var error = await Assert.ThrowsAsync<HubException>(
            () => player.InvokeAsync<PlayerJoined>(nameof(PlayerHub.Join), unknown, "Ada"));

        Assert.EndsWith(RoomErrors.NotFound.Code, error.Message);
    }

    [Fact]
    public async Task Only_the_games_host_can_control_it()
    {
        await using var game = await GameScenario.CreateAsync(factory);
        await game.JoinAsync("Ada");
        using var stranger = await HostClient.CreateSessionAsync(factory);
        await using var strangerHub = await GameScenario.ConnectHostAsync(factory, stranger);

        var start = await Assert.ThrowsAsync<HubException>(
            () => strangerHub.InvokeAsync(nameof(HostHub.StartGame), game.RoomCode));
        var rejoin = await Assert.ThrowsAsync<HubException>(
            () => strangerHub.InvokeAsync<HostGameState>(nameof(HostHub.RejoinGame), game.RoomCode));

        Assert.EndsWith(RoomErrors.NotHost.Code, start.Message);
        Assert.EndsWith(RoomErrors.NotHost.Code, rejoin.Message);
    }

    [Fact]
    public async Task Host_hub_requires_a_logged_in_host()
    {
        await using var anonymous = factory.CreateHubConnection("/hubs/host");

        await Assert.ThrowsAnyAsync<Exception>(() => anonymous.StartAsync(TestContext.Current.CancellationToken));
    }

    private static async Task<List<GameHistoryEntry>> WaitForHistoryAsync(HttpClient http)
    {
        // The finished game is saved right after the final screens are sent.
        for (var attempt = 0; attempt < 50; attempt++)
        {
            var history = await http.GetFromJsonAsync<List<GameHistoryEntry>>("/api/games", TestContext.Current.CancellationToken);
            if (history is { Count: > 0 })
            {
                return history;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The finished game was not saved.");
    }
}
