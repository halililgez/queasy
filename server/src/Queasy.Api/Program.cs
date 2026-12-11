using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Queasy.Api.Endpoints;
using Queasy.Api.Hubs;
using Queasy.Api.OpenApi;
using Queasy.Application;
using Queasy.Application.Games;
using Queasy.Infrastructure;
using Queasy.Infrastructure.Identity;
using Queasy.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddSerilog((services, logger) =>
    {
        logger.ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext();

        if (builder.Environment.IsDevelopment())
        {
            logger.WriteTo.Console(formatProvider: CultureInfo.InvariantCulture);
        }
        else
        {
            logger.WriteTo.Console(new RenderedCompactJsonFormatter());
        }
    });

    builder.Services.AddProblemDetails();
    builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecurityTransformer>());
    builder.Services.AddHealthChecks();
    builder.Services.AddSingleton(TimeProvider.System);

    builder.Services.AddAuthorization();
    builder.Services.AddIdentityApiEndpoints<HostUser>()
        .AddEntityFrameworkStores<QueasyDbContext>();

    // Browsers cannot set headers on WebSocket requests, so hub clients send the token in the query string.
    builder.Services.Configure<BearerTokenOptions>(IdentityConstants.BearerScheme, options =>
    {
        options.Events.OnMessageReceived = context =>
        {
            var token = context.Request.Query["access_token"];
            if (!string.IsNullOrEmpty(token) && context.Request.Path.StartsWithSegments("/hubs"))
            {
                context.Token = token;
            }

            return Task.CompletedTask;
        };
    });

    builder.Services.AddSignalR()
        .AddJsonProtocol(options => options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    builder.Services.AddSingleton<IGameClients, SignalRGameClients>();
    builder.Services.Configure<GameOptions>(builder.Configuration.GetSection(GameOptions.SectionName));

    builder.Services.AddApplication();
    builder.Services.AddInfrastructure();

    var app = builder.Build();

    if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<QueasyDbContext>().Database.MigrateAsync();
    }

    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseSerilogRequestLogging();

    app.UseAuthentication();
    app.UseAuthorization();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference(options => options.WithTitle("Queasy API"));
    }

    app.MapGroup("/api/auth").WithTags("Auth").MapIdentityApi<HostUser>();
    app.MapQuizEndpoints();
    app.MapGameEndpoints();
    // Names the bearer scheme: Identity's default scheme only picks bearer when an Authorization
    // header is present, and WebSocket clients send the token in the query string instead.
    app.MapHub<HostHub>("/hubs/host")
        .RequireAuthorization(policy => policy
            .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
            .RequireAuthenticatedUser());
    app.MapHub<PlayerHub>("/hubs/player");
    app.MapHealthChecks("/health");

    await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "The API terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
