using DashSystem.Agent.Options;
using Microsoft.Extensions.Options;

namespace DashSystem.Agent.Middleware;

public sealed class ApiKeyMiddleware : IMiddleware
{
    private const string HeaderName = "X-API-KEY";

    private readonly ILogger<ApiKeyMiddleware> _logger;
    private readonly IOptionsMonitor<ApiKeyOptions> _options;

    public ApiKeyMiddleware(ILogger<ApiKeyMiddleware> logger, IOptionsMonitor<ApiKeyOptions> options)
    {
        _logger = logger;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (path.Equals("/health", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var provided))
        {
            _logger.LogWarning("Requisição sem API Key. Path={Path} RemoteIp={RemoteIp}", path, context.Connection.RemoteIpAddress);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "missing_api_key" });
            return;
        }

        var expected = _options.CurrentValue.Key;
        if (string.IsNullOrWhiteSpace(expected) || !string.Equals(provided.ToString(), expected, StringComparison.Ordinal))
        {
            _logger.LogWarning("API Key inválida. Path={Path} RemoteIp={RemoteIp}", path, context.Connection.RemoteIpAddress);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new { error = "invalid_api_key" });
            return;
        }

        await next(context);
    }
}
