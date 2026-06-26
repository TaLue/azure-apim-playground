using System.Security.Cryptography;
using System.Text;
using Application.Common;
using Microsoft.Extensions.Options;

namespace Presentation.Middleware;

// Rejects requests that did not arrive through APIM. APIM attaches the shared
// X-Gateway-Key header (sourced from Key Vault) on every request; direct hits to the
// App Service URL lack it and get 403. Swagger is exempt so the local UI keeps working.
// This is a separate layer from APIM's JWT/subscription-key checks.
public class GatewayKeyMiddleware
{
    private const string HeaderName = "X-Gateway-Key";

    private readonly RequestDelegate _next;
    private readonly string _gatewayKey;

    public GatewayKeyMiddleware(RequestDelegate next, IOptions<GatewayOptions> options)
    {
        _next = next;
        _gatewayKey = options.Value.Key;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // No key configured (e.g. local dev) -> do not enforce, so dotnet run still works.
        if (string.IsNullOrEmpty(_gatewayKey))
        {
            await _next(context);
            return;
        }

        if (IsExemptPath(context.Request.Path))
        {
            await _next(context);
            return;
        }

        if (!IsValidGatewayKey(context.Request.Headers[HeaderName]))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "text/plain";
            await context.Response.WriteAsync("Forbidden: direct access not allowed.");
            return;
        }

        await _next(context);
    }

    private static bool IsExemptPath(PathString path)
    {
        return path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase);
    }

    private bool IsValidGatewayKey(string? provided)
    {
        if (string.IsNullOrEmpty(provided))
        {
            return false;
        }

        // Constant-time comparison to avoid leaking the key via timing.
        var providedBytes = Encoding.UTF8.GetBytes(provided);
        var expectedBytes = Encoding.UTF8.GetBytes(_gatewayKey);

        return CryptographicOperations.FixedTimeEquals(providedBytes, expectedBytes);
    }
}

public static class GatewayKeyMiddlewareExtensions
{
    public static IApplicationBuilder UseGatewayKey(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GatewayKeyMiddleware>();
    }
}
