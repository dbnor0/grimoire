using System.Diagnostics;
using System.Globalization;
using Grimoire.Common.Timing;

namespace Grimoire.Server.Host.Timing;

/// <summary>
/// For every <c>/api</c> request: writes the per-request <see cref="OperationTimer"/> totals as a
/// <c>Server-Timing</c> header (e.g. <c>db;dur=4.2, es;dur=9.8, total;dur=16.1</c>) and logs a TIMING line.
/// The header is added when the response starts, so error responses carry it too.
/// </summary>
public class ServerTimingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ServerTimingMiddleware> _logger;

    public ServerTimingMiddleware(RequestDelegate next, ILogger<ServerTimingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, OperationTimer timer)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        long start = Stopwatch.GetTimestamp();
        string? header = null;

        context.Response.OnStarting(() =>
        {
            header = BuildHeader(timer, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            context.Response.Headers["Server-Timing"] = header;
            return Task.CompletedTask;
        });

        await _next(context);

        header ??= BuildHeader(timer, Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        _logger.LogInformation(
            "TIMING {Method} {Path} {StatusCode} {ServerTiming}",
            context.Request.Method, context.Request.Path, context.Response.StatusCode, header);
    }

    private static string BuildHeader(OperationTimer timer, double totalMs) =>
        string.Join(", ", timer.Snapshot()
            .Select(kv => Format(kv.Key, kv.Value))
            .Append(Format("total", totalMs)));

    private static string Format(string name, double ms) =>
        string.Create(CultureInfo.InvariantCulture, $"{name};dur={ms:0.0}");
}
