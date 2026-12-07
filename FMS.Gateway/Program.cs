using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

// CORS lives here now: the browser only ever talks to the Gateway, so the
// downstream API no longer needs its own CORS policy.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (allowedOrigins is not { Length: > 0 })
    allowedOrigins = new[] { "http://localhost:5173", "http://localhost:5174" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod());
});

// Same brute-force limit the API used to enforce for login/register, now applied
// once at the edge for every client that reaches /api/auth/* - see NOTES.md for
// why this moved here instead of staying only in the API.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// Every request gets a correlation id: reuse the caller's if it sent one,
// otherwise mint one here. Downstream services receive it as a request header
// (YARP forwards it along with the rest of the request) and the caller gets it
// back on the response, so one id can be traced across the Gateway, the API and
// FMS.Notifications.
app.Use(async (context, next) =>
{
    const string headerName = "X-Correlation-ID";

    var correlationId = context.Request.Headers.TryGetValue(headerName, out var existing)
        && !string.IsNullOrWhiteSpace(existing)
        ? existing.ToString()
        : Guid.NewGuid().ToString();

    context.Request.Headers[headerName] = correlationId;
    context.Response.Headers[headerName] = correlationId;

    await next();
});

app.UseCors("AllowFrontend");
app.UseRateLimiter();

app.MapReverseProxy();

app.Run();
