using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Queasy.Api.Endpoints;
using Queasy.Api.OpenApi;
using Queasy.Application;
using Queasy.Infrastructure;
using Queasy.Infrastructure.Identity;
using Queasy.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
    .CreateBootstrapLogger();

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
