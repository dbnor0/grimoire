using Grimoire.Server.Host.Configuration;
using Grimoire.Server.Host.Timing;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(o =>
{
    o.SingleLine = true;
    o.TimestampFormat = "HH:mm:ss.fff ";
});

builder.Services
    .AddApi()
    .AddMariaDbDatabase(builder.Configuration)
    .AddElasticsearchSearch(builder.Configuration)
    .AddS3FileStorage(builder.Configuration)
    .AddServerCore()
    .AddScheduling()
    .AddSync(builder.Configuration)
    .AddCards()
    .AddUsers()
    .AddCollectionCards();

WebApplication app = builder.Build();

// Outermost, so error and status-code-page responses are timed too.
app.UseMiddleware<ServerTimingMiddleware>();
// Known exceptions → mapped ProblemDetails (GrimoireExceptionHandler); anything else → 500 without a stack trace.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    await app.Services.ApplyMariaDbMigrationsAsync();
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
