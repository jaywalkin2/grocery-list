using System.Text.RegularExpressions;

namespace GroceryList.Api;

/// <summary>
/// Uses the X-Request-Id sent by the BFF (or makes one), puts it in the logging
/// scope of everything logged during the request, and echoes it on the response.
/// </summary>
public static partial class RequestId
{
    public const string Header = "X-Request-Id";

    [GeneratedRegex("^[A-Za-z0-9._:-]{1,128}$")]
    private static partial Regex SafeId();

    public static IApplicationBuilder UseRequestId(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var incoming = context.Request.Headers[Header].ToString();
            var id = SafeId().IsMatch(incoming) ? incoming : Guid.NewGuid().ToString();

            context.TraceIdentifier = id;
            // Set as the response starts: the exception handler clears headers set before it runs.
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[Header] = id;
                return Task.CompletedTask;
            });

            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("GroceryList.Api.Request");
            // "RequestId" is already taken by ASP.NET Core (it holds the connection id).
            using (logger.BeginScope("X-Request-Id: {XRequestId}", id))
            {
                var started = TimeProvider.System.GetTimestamp();
                await next(context);
                logger.LogInformation("{Method} {Path} -> {StatusCode} in {ElapsedMs:0}ms",
                    context.Request.Method, context.Request.Path, context.Response.StatusCode,
                    TimeProvider.System.GetElapsedTime(started).TotalMilliseconds);
            }
        });
}
