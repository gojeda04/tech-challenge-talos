using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace TalosChallenge.WebApi.Infrastructure.Auth
{
    public sealed class ApiKeyMiddleware(RequestDelegate next, IOptions<ApiKeyOptions> options)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            // Opcional: si luego agregas OpenAPI o /health, puedes excluirlos aquí:
            // if (context.Request.Path.StartsWithSegments("/openapi") ||
            //     context.Request.Path.StartsWithSegments("/health"))
            // {
            //     await next(context);
            //     return;
            // }

            var expectedKey = options.Value.Key;

            if (string.IsNullOrWhiteSpace(expectedKey))
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "API Key not configured",
                    status = StatusCodes.Status500InternalServerError
                });
                return;
            }

            if (!context.Request.Headers.TryGetValue(ApiKeyOptions.HeaderName, out var extractedKey)
                || string.IsNullOrWhiteSpace(extractedKey))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "API Key is missing",
                    status = StatusCodes.Status401Unauthorized
                });
                return;
            }

            var expectedBytes = Encoding.UTF8.GetBytes(expectedKey);
            var actualBytes = Encoding.UTF8.GetBytes(extractedKey.ToString());

            if (!CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    title = "Invalid API Key",
                    status = StatusCodes.Status401Unauthorized
                });
                return;
            }

            await next(context);
        }
    }
}
