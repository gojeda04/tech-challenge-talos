using TalosChallenge.WebApi.Infrastructure.Auth;
using TalosChallenge.WebApi.Infrastructure.Middleware;

namespace TalosChallenge.WebApi.Extensions
{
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
            // Captura excepciones no controladas y responde un ProblemDetails genérico (500) sin filtrar detalles internos.
            app.UseExceptionHandler();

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

            // Valida que cada petición traiga el header X-API-KEY correcto; si no, responde 401.
            app.UseMiddleware<ApiKeyMiddleware>();

            // Devuelve la misma instancia de WebApplication para seguir configurando endpoints.
            return app;
        }
    }
}
