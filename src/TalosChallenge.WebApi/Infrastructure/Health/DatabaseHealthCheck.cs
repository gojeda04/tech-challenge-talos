using Microsoft.Extensions.Diagnostics.HealthChecks;
using TalosChallenge.WebApi.Infrastructure.Database;

namespace TalosChallenge.WebApi.Infrastructure.Health;

/// <summary>
/// Verifica que la API pueda conectarse a la base de datos SQLite.
/// </summary>
public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await db.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database is reachable.")
                : HealthCheckResult.Unhealthy("Database is not reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connectivity check failed.", ex);
        }
    }
}
