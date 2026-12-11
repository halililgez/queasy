using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Queasy.Application.Quizzes;
using Queasy.IntegrationTests.Infrastructure;

namespace Queasy.IntegrationTests;

public class QuizEndpointsTests(QueasyApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static QuizInput ValidQuiz(string title = "Space") => new(title,
    [
        new QuestionInput("Closest planet to the Sun?", ["Mercury", "Venus", "Mars"], 0, 20),
        new QuestionInput("Is the Moon a planet?", ["Yes", "No"], 1, 10),
    ]);

    [Fact]
    public async Task Created_quiz_can_be_read_back()
    {
        using var client = await HostClient.CreateAsync(factory);

        var create = await client.PostAsJsonAsync("/api/quizzes", ValidQuiz(), Ct);
        var created = await create.Content.ReadFromJsonAsync<QuizDetails>(Ct);

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        Assert.Equal($"/api/quizzes/{created!.Id}", create.Headers.Location?.AbsolutePath);

        var stored = await client.GetFromJsonAsync<QuizDetails>(create.Headers.Location, Ct);
        Assert.Equal("Space", stored!.Title);
        Assert.Equal(2, stored.Questions.Count);
        Assert.Equal(["Mercury", "Venus", "Mars"], stored.Questions[0].Options);
        Assert.Equal(1, stored.Questions[1].CorrectOptionIndex);
        Assert.Equal(10, stored.Questions[1].TimeLimitSeconds);
    }

    [Fact]
    public async Task Text_is_trimmed_on_save()
    {
        using var client = await HostClient.CreateAsync(factory);
        var input = new QuizInput("  Padded  ", [new QuestionInput(" Q? ", [" a ", "b"], 0, 5)]);

        var created = await (await client.PostAsJsonAsync("/api/quizzes", input, Ct))
            .Content.ReadFromJsonAsync<QuizDetails>(Ct);

        Assert.Equal("Padded", created!.Title);
        Assert.Equal("Q?", created.Questions[0].Text);
        Assert.Equal(["a", "b"], created.Questions[0].Options);
    }

    [Fact]
    public async Task Hosts_list_only_their_own_quizzes()
    {
        using var alice = await HostClient.CreateAsync(factory);
        using var bob = await HostClient.CreateAsync(factory);
        await alice.PostAsJsonAsync("/api/quizzes", ValidQuiz("Alice 1"), Ct);
        await alice.PostAsJsonAsync("/api/quizzes", ValidQuiz("Alice 2"), Ct);
        await bob.PostAsJsonAsync("/api/quizzes", ValidQuiz("Bob 1"), Ct);

        var list = await alice.GetFromJsonAsync<List<QuizSummary>>("/api/quizzes", Ct);

        Assert.Equal(["Alice 2", "Alice 1"], list!.Select(q => q.Title));
        Assert.All(list!, q => Assert.Equal(2, q.QuestionCount));
    }

    [Fact]
    public async Task Update_replaces_the_whole_quiz()
    {
        using var client = await HostClient.CreateAsync(factory);
        var created = await CreateAsync(client);
        var replacement = new QuizInput("Renamed", [new QuestionInput("Only question", ["x", "y", "z", "w"], 3, 60)]);

        var update = await client.PutAsJsonAsync($"/api/quizzes/{created.Id}", replacement, Ct);
        var stored = await client.GetFromJsonAsync<QuizDetails>($"/api/quizzes/{created.Id}", Ct);

        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Renamed", stored!.Title);
        var question = Assert.Single(stored.Questions);
        Assert.Equal(3, question.CorrectOptionIndex);
        Assert.True(stored.UpdatedAt >= created.UpdatedAt);
    }

    [Fact]
    public async Task Deleted_quiz_is_gone()
    {
        using var client = await HostClient.CreateAsync(factory);
        var created = await CreateAsync(client);

        var delete = await client.DeleteAsync($"/api/quizzes/{created.Id}", Ct);
        var get = await client.GetAsync($"/api/quizzes/{created.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
    }

    [Fact]
    public async Task Another_hosts_quiz_looks_like_it_does_not_exist()
    {
        using var owner = await HostClient.CreateAsync(factory);
        using var stranger = await HostClient.CreateAsync(factory);
        var created = await CreateAsync(owner);
        var url = $"/api/quizzes/{created.Id}";

        var get = await stranger.GetAsync(url, Ct);
        var put = await stranger.PutAsJsonAsync(url, ValidQuiz("Hijacked"), Ct);
        var delete = await stranger.DeleteAsync(url, Ct);

        Assert.All([get, put, delete], r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal("quiz.not_found", (await ReadProblemAsync(get)).GetProperty("code").GetString());
        Assert.Equal("Space", (await owner.GetFromJsonAsync<QuizDetails>(url, Ct))!.Title);
    }

    [Fact]
    public async Task Unknown_quiz_returns_404()
    {
        using var client = await HostClient.CreateAsync(factory);

        var response = await client.PutAsJsonAsync($"/api/quizzes/{Guid.NewGuid()}", ValidQuiz(), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public static TheoryData<string, QuizInput, string, string> InvalidQuizzes => new()
    {
        { "blank title", new QuizInput(" ", [Q()]), "title", "quiz.title_required" },
        { "long title", new QuizInput(new string('t', 121), [Q()]), "title", "quiz.title_too_long" },
        { "no questions", new QuizInput("Quiz", []), "questions", "quiz.questions_required" },
        { "one option", new QuizInput("Quiz", [Q(options: ["a"])]), "questions[0].options", "quiz.options_count" },
        { "five options", new QuizInput("Quiz", [Q(options: ["a", "b", "c", "d", "e"])]), "questions[0].options", "quiz.options_count" },
        { "blank option", new QuizInput("Quiz", [Q(options: ["a", ""])]), "questions[0].options[1]", "quiz.option_required" },
        { "correct option out of range", new QuizInput("Quiz", [Q(correct: 2)]), "questions[0].correctOptionIndex", "quiz.correct_option_invalid" },
        { "too fast", new QuizInput("Quiz", [Q(seconds: 4)]), "questions[0].timeLimitSeconds", "quiz.time_limit_out_of_range" },
        { "too slow", new QuizInput("Quiz", [Q(seconds: 61)]), "questions[0].timeLimitSeconds", "quiz.time_limit_out_of_range" },
        { "blank question", new QuizInput("Quiz", [Q(text: "")]), "questions[0].text", "quiz.question_text_required" },
    };

    [Theory]
    [MemberData(nameof(InvalidQuizzes))]
    public async Task Invalid_quiz_is_rejected_with_a_field_error_code(
        string scenario, QuizInput input, string field, string code)
    {
        using var client = await HostClient.CreateAsync(factory);

        var response = await client.PostAsJsonAsync("/api/quizzes", input, Ct);

        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, scenario);
        var codes = (await ReadProblemAsync(response)).GetProperty("errorCodes").GetProperty(field);
        Assert.Contains(code, codes.EnumerateArray().Select(c => c.GetString()));
    }

    private static QuestionInput Q(string text = "Question?", string[]? options = null, int correct = 0, int seconds = 20) =>
        new(text, options ?? ["a", "b"], correct, seconds);

    private static async Task<QuizDetails> CreateAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/quizzes", ValidQuiz(), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<QuizDetails>(Ct))!;
    }

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
}
