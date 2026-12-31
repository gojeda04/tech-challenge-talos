namespace TalosChallenge.WebApi.Infrastructure.Middleware;

/// <summary>
/// Agrega headers básicos de seguridad a todas las respuestas HTTP.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";

        return next(context);
    }
}
