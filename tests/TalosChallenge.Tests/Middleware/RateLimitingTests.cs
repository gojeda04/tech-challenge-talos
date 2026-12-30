using System.Net;
using TalosChallenge.Tests.Infrastructure;

namespace TalosChallenge.Tests.Middleware;

/// <summary>
/// Tests de integración para el middleware global de rate limiting.
/// </summary>
public sealed class RateLimitingTests
{
    /// <summary>
    /// Verifica que al superar <c>PermitLimit</c> dentro de la ventana fija la API responda
    /// <c>429 Too Many Requests</c> e incluya el header <c>Retry-After</c>.
    /// </summary>
    [Fact]
    public async Task Requests_ExceedingPermitLimit_Returns429WithRetryAfter()
    {
        // Instancia aislada con límite de 2 peticiones por ventana de 60 segundos.
        using var factory = CustomWebApplicationFactory.WithRateLimit(permitLimit: 2, windowSeconds: 60);
        var client = factory.CreateAuthorizedClient();

        // Las dos primeras peticiones se permiten; la tercera excede el límite.
        var first = await client.GetAsync("/users");
        var second = await client.GetAsync("/users");
        var third = await client.GetAsync("/users");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.True(third.Headers.Contains("Retry-After"));
    }
}