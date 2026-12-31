using Scalar.AspNetCore;
using TalosChallenge.WebApi.Infrastructure.Security;

namespace TalosChallenge.WebApi.Extensions;

/// <summary>
/// Métodos de extensión para configurar el pipeline HTTP de la aplicación.
/// </summary>
public static class WebApplicationExtensions
{
    /// <summary>
    /// Agrega los middlewares globales que se ejecutan en cada petición que entra a la API.
    /// </summary>
    public static WebApplication UseAppMiddlewares(this WebApplication app)
    {
        // Captura excepciones no controladas y responde ProblemDetails uniforme con traceId.
        app.UseExceptionHandler();

        // Devuelve ProblemDetails para códigos de error sin body (ej. 404 de ruta inexistente).
        app.UseStatusCodePages();

        // En entornos que no sean Development, exige HTTPS con HSTS.
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        // Redirige automáticamente las peticiones HTTP a HTTPS.
        app.UseHttpsRedirection();

        // Agrega headers básicos de seguridad en cada respuesta.
        app.UseMiddleware<SecurityHeadersMiddleware>();

        // Aplica el límite de peticiones por IP antes de validar la API Key (frena ráfagas y fuerza bruta).
        app.UseRateLimiter();

        // Excluye /health (y /openapi, /scalar en Development) de la autenticación por API Key.
        app.UseWhen(
            context =>
                !context.Request.Path.StartsWithSegments("/health") &&
                !(app.Environment.IsDevelopment() &&
                  (context.Request.Path.StartsWithSegments("/openapi") ||
                   context.Request.Path.StartsWithSegments("/scalar"))),
            branch => branch.UseMiddleware<ApiKeyMiddleware>());

        // Endpoint de salud (/health): 200 Healthy o 503 Unhealthy según conectividad con SQLite.
        app.MapHealthChecks("/health");

        // Documentación interactiva OpenAPI + Scalar solo en Development.
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            app.MapScalarApiReference();
        }

        return app;
    }
}
