using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace TalosChallenge.WebApi.Infrastructure.Security;

/// <summary>
/// Middleware que valida el header <c>X-API-KEY</c> usando comparación en tiempo constante sobre hashes SHA-256.
/// Falla rápido al iniciar si no hay API Key configurada.
/// </summary>
public sealed class ApiKeyMiddleware(
    RequestDelegate next,
    IOptions<ApiKeyOptions> options,
    ILogger<ApiKeyMiddleware> logger)
{
    private readonly byte[] _expectedHash = Hash(
        !string.IsNullOrWhiteSpace(options.Value.Key)
            ? options.Value.Key
            : throw new InvalidOperationException("Falta configurar ApiKey:Key."));

    public async Task InvokeAsync(HttpContext context)
    {
        var receivedKey = context.Request.Headers[ApiKeyOptions.HeaderName].ToString();

        if (!CryptographicOperations.FixedTimeEquals(Hash(receivedKey), _expectedHash))
        {
            // Nunca registrar la clave recibida.
            logger.LogWarning(
                "API Key ausente o inválida en {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                title = string.IsNullOrWhiteSpace(receivedKey) ? "API Key is missing" : "Invalid API Key",
                status = StatusCodes.Status401Unauthorized
            });
            return;
        }

        await next(context);
    }

    // Hashear ambas claves iguala su longitud antes de FixedTimeEquals.
    private static byte[] Hash(string value) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
