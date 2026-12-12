# Queasy

[![CI](https://github.com/halililgez/queasy/actions/workflows/ci.yml/badge.svg)](https://github.com/halililgez/queasy/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

A live quiz game, the kind you play in a classroom or at a meetup. A host puts the
questions on a big screen, players answer from their phones, and the fastest correct
answers win. The name is _quiz_ + _easy_.

Built with ASP.NET Core 10, SignalR, PostgreSQL and Vue 3. The point of the project is
less the feature list than how it is built: a server that owns the clock, game rules in
a framework-free domain that is tested on its own, one command loop per room instead of
locks, and end-to-end tests that drive real SignalR clients.

<!-- Demo: record a game (host screen + a phone) and save it as docs/demo.gif -->
<!-- ![A game of Queasy: the host's stage on the left, a player's phone on the right](docs/demo.gif) -->

## Features

**For the host** (signed in with email and password)

- Write quizzes: 2–4 options per question, one correct answer, 5–60 seconds each.
- Start a game from a quiz and get a 6-digit room code.
- A stage view for a projector: the lobby filling up, the question with a countdown,
  how many have answered, the answer distribution, the leaderboard and a final podium.
- A list of past games with their final standings.

**For players** (no account)

- Join with the room code and a nickname, on a screen built for phones.
- Tap an answer, then see whether it was right, the points earned and your rank.
- Lock the phone or reload the page and come back as the same player, mid-question.

**Both** screens are available in English and Turkish.

## Architecture

```mermaid
flowchart TB
    subgraph Browser
        Host["Host stage<br/>(Vue)"]
        Player["Player phone<br/>(Vue)"]
    end

    subgraph Api["Queasy.Api"]
        Rest["Minimal APIs<br/>/api/auth, /api/quizzes, /api/games"]
        HostHub["HostHub<br/>typed by IHostClient"]
        PlayerHub["PlayerHub<br/>typed by IPlayerClient"]
    end

    subgraph App["Queasy.Application"]
        QuizService
        GameService
        Room["GameRoom<br/>one command loop per room"]
    end

    Domain["Queasy.Domain<br/>Game state machine, scoring, rules"]

    subgraph Infra["Queasy.Infrastructure"]
        Store["InMemoryGameStore<br/>(IGameStore)"]
        Cleanup["ExpiredRoomCleanup<br/>background service"]
        Ef["EF Core + Identity"]
    end

    Db[("PostgreSQL")]

    Host -- "HTTPS" --> Rest
    Host -- "WebSocket" --> HostHub
    Player -- "WebSocket" --> PlayerHub
    Rest --> QuizService
    HostHub --> GameService
    PlayerHub --> GameService
    GameService --> Store
    Store --> Room
    Room --> Domain
    Cleanup --> Store
    QuizService --> Ef
    GameService -- "results of finished games" --> Ef
    Ef --> Db
```

The server is split into four projects, and each dependency points inwards:

| Project                 | Holds                                                                                                                       | Depends on                |
| ----------------------- | --------------------------------------------------------------------------------------------------------------------------- | ------------------------- |
| `Queasy.Domain`         | The `Game` state machine, scoring, quiz and nickname rules, room codes. Plain C#: no packages, no clock, no I/O.           | nothing                   |
| `Queasy.Application`    | Use cases (`QuizService`, `GameService`), the room loop, the contracts sent to clients and the ports (`IGameStore`, `IQuizRepository`…). | Domain                    |
| `Queasy.Infrastructure` | EF Core with PostgreSQL, ASP.NET Core Identity, the in-memory game store and the cleanup service.                          | Application               |
| `Queasy.Api`            | Minimal API endpoints, the two SignalR hubs, auth, ProblemDetails, OpenAPI, Serilog, composition.                          | Application, Infrastructure |

A test checks that the domain assembly references nothing but the .NET base library, so
the rule cannot quietly erode.

The hubs are thin: each method resolves the caller and forwards to `GameService`. Both
are strongly typed (`Hub<IHostClient>`, `Hub<IPlayerClient>`), so every message the
server can send is a method on an interface and the compiler checks its shape.

### Game flow

```mermaid
stateDiagram-v2
    [*] --> Lobby
    Lobby --> Question: host starts (at least one player)
    Question --> Reveal: time is up, or everyone answered
    Reveal --> Leaderboard: host presses Next
    Leaderboard --> Question: host presses Next
    Leaderboard --> Finished: after the last question
    Finished --> [*]

    Lobby --> Cancelled
    Question --> Cancelled
    Reveal --> Cancelled
    Leaderboard --> Cancelled
    Cancelled --> [*]

    note right of Cancelled
        The host cancels, the host is gone for 60 s,
        or nothing happens for 30 min.
    end note
```

Every transition lives in `Game`, and every move that is not allowed in the current phase
returns `game.wrong_phase` and leaves the game unchanged. Domain tests cover each valid
transition and each invalid one.

**Scoring.** A correct answer earns between 1000 points (instantly) and 500 (at the last
moment), falling linearly with the response time; a wrong or late answer earns 0:

```text
points = round(1000 − 500 × responseTime / timeLimit)
```

This formula exists in one place, `ScoreCalculator`, and its tests pin the edges.

## Technical decisions

### The server owns the clock

The question timer runs on the server. When a question opens, the server records the
time; when an answer arrives, the server measures the response time against that
record. The client clock is never asked. An answer that arrives after the deadline is
rejected with `game.answer_too_late`, even if the player tapped in time on a phone whose
clock is fast. Clients get the time remaining, not a deadline, and count down from it.

The domain never reads the clock itself: every operation on `Game` takes `now` as an
argument. That keeps it pure and makes time trivial to test. Above the domain, the
application uses .NET's `TimeProvider`, and the integration tests swap in a
`FakeTimeProvider`, so a 20-second question or a 30-minute idle timeout is tested in
milliseconds, deterministically.

The correct answer stays on the server until the question closes. `QuestionView`, the
message that opens a question, has no field for it; it first appears in the reveal.

### One command loop per room, no locks

Many players answer the same question within the same second, while timers fire and the
host presses buttons. Each room serialises all of this through a single queue: a
`Channel<Func<Task>>` with one reader. A hub call enqueues a command and awaits its
result; the room's loop runs commands one at a time.

So the `Game` object is only ever touched by one thread, and it is deliberately not
thread-safe. This was chosen over the alternatives:

- **A lock per room** works for synchronous code, but commands also send SignalR messages,
  which are async, and holding a lock across `await` needs `SemaphoreSlim` and care about
  ordering and re-entrancy.
- **Concurrent collections** would make individual operations safe, but not the rules
  that span several of them, such as "close the question once everyone has answered".

With the loop, those rules are ordinary sequential code. A player answering twice is
handled by the domain refusing the second answer, not by a race to be won. Timers
(question deadline, host grace period) enqueue a command too, so they never run
alongside a player's answer. Rooms are independent, so a busy room never slows another.

### In-memory game store, Redis next

A running game lives in memory, behind `IGameStore`. Games are short and hot: every
answer reads and writes the room, and losing a game in progress when the server restarts
is acceptable for this kind of app. Only what outlives a game goes to PostgreSQL: hosts,
quizzes and the results of finished games. When a game starts, it takes a snapshot of the
quiz, so editing the quiz mid-game changes nothing.

This works for a single server. Scaling out needs two things, described in the
[roadmap](#roadmap): a Redis backplane for SignalR and a store that is shared between
servers.

### Reconnecting

When a player joins, the server returns a `playerToken`, which the client keeps in
`localStorage`. If the connection drops (a locked phone, a reload, a lift), the client
reconnects and calls `Rejoin` with the token. The server attaches the new connection to
the same player and sends the full state of the game, so the screen is redrawn from the
server's state rather than from whatever the client remembered. A player who rejoins
mid-question can still answer it, once.

The host works the same way, identified by their account. While the host is away, players
see that the host disconnected; if the host does not return within 60 seconds, the game
is cancelled and everyone is told why.

### Cleaning up rooms

A background service (`ExpiredRoomCleanup`) asks every room once a minute whether it has
expired. The room answers on its own loop, so the cleanup never races a late answer. A
game with no activity for 30 minutes is cancelled, with players and host told why, and
removed. A finished or cancelled game stays for 10 more minutes, so someone who reloads
the page still sees the result, then is removed. All of these durations are settings
(`Games` section).

### Authentication

Hosts sign in with ASP.NET Core Identity's API endpoints (`MapIdentityApi`), which
provide registration, login and refresh tokens with almost no custom code. Writing JWT
issuing by hand would add code and risk without adding anything this app needs. The host
hub accepts the bearer token from the query string, since browsers cannot set headers on
a WebSocket request; the integration tests connect exactly that way.

### Errors as codes

The API returns errors as ProblemDetails, and every error carries a stable code, such as
`quiz.options_count`, `room.not_found` or `game.answer_too_late`. The client translates
codes into English or Turkish. A client test fails if any code the server can return has
no translation in either language. Quiz validation uses the same rules as the domain
(`QuizRules`), so a quiz that saves is always one that can be played.

## Running locally

### With Docker

You need Docker with Compose.

```bash
cp .env.example .env
docker compose up --build
```

Open <http://localhost:8080>. PostgreSQL, the API and the web app start together, and the
API applies database migrations on startup. Register as a host, write a quiz and start a
game; to play, open the same address on a phone (or in another window) and enter the room
code.

### Without Docker

You need the .NET 10 SDK, Node.js 22.18 or later, and PostgreSQL. The easiest way to get
the database is still Compose, which publishes it on port 5433:

```bash
cp .env.example .env
docker compose up -d postgres
```

Then run the API and the web app in two terminals:

```bash
dotnet run --project server/src/Queasy.Api --launch-profile http
```

```bash
cd client
npm ci
npm run dev
```

The web app is at <http://localhost:5173> and forwards `/api` and `/hubs` to the API on
<http://localhost:5080>. In development, the API reference is at
<http://localhost:5080/scalar>.

To use your own PostgreSQL, change `ConnectionStrings:Queasy` in
`server/src/Queasy.Api/appsettings.Development.json`.

## Tests

```bash
cd server
dotnet test
```

```bash
cd client
npm test
```

- **Domain tests** (xUnit) cover every phase transition and every invalid one, the scoring
  formula at its edges, answers on the deadline and after it, a second answer, nickname
  and quiz rules, and a full three-player game.
- **Integration tests** start the API with `WebApplicationFactory`, use a real PostgreSQL in
  a container (Testcontainers) and connect real SignalR clients over WebSockets. One test
  plays a whole game: a host opens a room, three players join, they answer, the
  leaderboard is shown and the game finishes. Others cover running out of time, players
  and hosts reconnecting, the host not coming back, and rooms being cleaned up. The clock
  is a `FakeTimeProvider`, so nothing waits in real time.
- **Client tests** (Vitest) cover the auth and game stores, reconnection, the countdown
  and that both languages have every key and every error code.

The integration tests need Docker running. CI runs all of them on every pull request,
together with linting, a production build of the client and a build of the Docker images.

## Project layout

```text
queasy/
├─ server/
│  ├─ src/
│  │  ├─ Queasy.Domain/          game state machine, scoring, rules
│  │  ├─ Queasy.Application/     use cases, room loop, ports
│  │  ├─ Queasy.Infrastructure/  EF Core, Identity, in-memory store, cleanup
│  │  └─ Queasy.Api/             endpoints, hubs, auth, composition
│  └─ tests/
│     ├─ Queasy.Domain.Tests/
│     └─ Queasy.IntegrationTests/
├─ client/                       Vue 3, Vite, Pinia, Tailwind, vue-i18n
├─ docker-compose.yml
└─ .github/workflows/ci.yml
```

## Roadmap

- **Run on several servers.** Add the Redis backplane for SignalR
  (`AddStackExchangeRedis`), so a message sent from one server reaches clients connected
  to another. That alone is not enough, because each room's state still lives in one
  server's memory. The next step is to route every connection of a room to the server
  that owns it, or to move room state into Redis behind the existing `IGameStore`, with
  Redis key expiry replacing the cleanup service.
- **Keep games across restarts**, by storing room state outside the process, which the
  Redis store above would also give.
- **Images in questions.**
- **Team mode.**
- **Richer reports** for hosts, built on the results already stored for every finished
  game.

## License

[MIT](LICENSE)
