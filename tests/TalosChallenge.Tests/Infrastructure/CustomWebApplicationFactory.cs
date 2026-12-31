using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TalosChallenge.WebApi.Infrastructure.Audit;
using TalosChallenge.WebApi.Infrastructure.Database;
using TalosChallenge.WebApi.Infrastructure.Security;

namespace TalosChallenge.Tests.Infrastructure;

/// <summary>
/// Fábrica de servidor de pruebas que levanta la API con SQLite en memoria
/// y configuración controlada para tests de integración.
/// </summary>
public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// API Key válida utilizada por los clientes autorizados en los tests.
    /// </summary>
    public const string TestApiKey = "API-KEY-TEST";

    /// <summary>
    /// Ruta del archivo temporal de auditoría usado por esta instancia de pruebas.
    /// </summary>
    public string AuditLogPath { get; } = Path.Combine(Path.GetTempPath(), $"talos-audit-{Guid.NewGuid():N}.log");

    // Se mantiene abierta durante la vida de la factory porque SQLite en memoria
    // destruye la base de datos al cerrarse la última conexión.
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly int _permitLimit;
    private readonly int _windowSeconds;

    /// <summary>
    /// Crea una instancia con un límite alto de rate limiting para que los tests
    /// funcionales no reciban respuestas 429 inesperadas.
    /// </summary>
    /// <remarks>
    /// xUnit exige un único constructor público sin parámetros para usar la clase como <see cref="IClassFixture{TFixture}"/>.
    /// </remarks>
    public CustomWebApplicationFactory() : this(1000, 60) { }

    private CustomWebApplicationFactory(int permitLimit, int windowSeconds)
    {
        _permitLimit = permitLimit;
        _windowSeconds = windowSeconds;
    }

    /// <summary>
    /// Crea una instancia aislada con un límite de peticiones personalizado para probar rate limiting.
    /// </summary>
    /// <param name="permitLimit">Cantidad máxima de peticiones permitidas por ventana.</param>
    /// <param name="windowSeconds">Duración de la ventana fija en segundos.</param>
    public static CustomWebApplicationFactory WithRateLimit(int permitLimit, int windowSeconds = 60) =>
        new(permitLimit, windowSeconds);

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        // UseSetting aplica los valores antes de que WebApplication.CreateBuilder lea appsettings.json
        // en ServiceCollectionExtensions.AddAppServices(...).
        builder.UseSetting("ApiKey:Key", TestApiKey);
        builder.UseSetting("RateLimiting:PermitLimit", _permitLimit.ToString());
        builder.UseSetting("RateLimiting:WindowSeconds", _windowSeconds.ToString());
        builder.UseSetting("Audit:LogPath", AuditLogPath);

        builder.ConfigureServices(services =>
        {
            // Reemplaza la conexión SQLite a archivo por la conexión en memoria aislada manteniendo el AuditInterceptor.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.AddDbContext<AppDbContext>((sp, options) => options
                .UseSqlite(_connection)
                .AddInterceptors(sp.GetRequiredService<AuditInterceptor>()));

            // Crea el esquema y aplica datos semilla en la base en memoria.
            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Database.EnsureCreated();
        });
    }

    /// <summary>
    /// Crea un <see cref="HttpClient"/> con el header <c>X-API-KEY</c> válido preconfigurado.
    /// </summary>
    public HttpClient CreateAuthorizedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiKeyOptions.HeaderName, TestApiKey);
        return client;
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _connection.Dispose();
            if (File.Exists(AuditLogPath))
            {
                File.Delete(AuditLogPath);
            }
        }
    }
}