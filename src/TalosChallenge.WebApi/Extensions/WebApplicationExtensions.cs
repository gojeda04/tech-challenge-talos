using TalosChallenge.WebApi.Auth;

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
            // Redirige automáticamente las peticiones HTTP a HTTPS.
            app.UseHttpsRedirection();

            // Aplica el límite de peticiones por IP antes de validar la API Key (frena ráfagas y fuerza bruta).
            app.UseRateLimiter();

            // Valida que cada petición traiga el header X-API-KEY correcto; si no, responde 401.
            app.UseMiddleware<ApiKeyMiddleware>();

            // Devuelve la misma instancia de WebApplication para seguir configurando endpoints.
            return app;
        }
    }
}
