using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using TalosChallenge.WebApi.Infrastructure.Auth;
using TalosChallenge.WebApi.Infrastructure.Database;

namespace TalosChallenge.WebApi.Extensions
{
    /// <summary>
    /// Métodos de extensión para registrar los servicios de la app en el contenedor de dependencias.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registra la base de datos, seguridad, validadores, handlers y configuraciones principales de la API.
        /// </summary>
        public static IServiceCollection AddAppServices(this IServiceCollection services, IConfiguration configuration)
        {
            // Lee la cadena de conexión "DefaultConnection" desde appsettings.json.
            var connectionString = configuration.GetConnectionString("DefaultConnection");
            // Registra el DbContext usando SQLite como motor de base de datos.
            services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));

            // Obtiene la sección "ApiKey" desde appsettings.json.
            var apiKeyOptionsSection = configuration.GetSection(ApiKeyOptions.SectionName);
            // Enlaza esa sección con la clase ApiKeyOptions para poder inyectarla con IOptions<ApiKeyOptions>.
            services.Configure<ApiKeyOptions>(apiKeyOptionsSection);

            // Habilita respuestas estándar ProblemDetails para errores no controlados.
            services.AddProblemDetails();

            // Registra todos los validadores de FluentValidation de este ensamblado.
            services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);

            // Registra automáticamente todos los handlers CQRS (*Handler) como Scoped.
            services.AddApplicationHandlers();

            // Lee los límites desde configuración (por defecto 60 requests por minuto).
            // Así, en los tests con WebApplicationFactory se puede subir el límite sin tocar este código.
            var permitLimit = configuration.GetValue("RateLimiting:PermitLimit", 60);
            var windowSeconds = configuration.GetValue("RateLimiting:WindowSeconds", 60);

            // Configura Rate Limiting global con ventana fija por IP.
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = TimeSpan.FromSeconds(windowSeconds),
                            QueueLimit = 0 // Sin cola: si se pasa del límite, rechaza directo con 429.
                        }));

                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

                    // Si el limitador informa cuánto falta para reintentar, lo devolvemos en el header Retry-After.
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
                    }

                    await context.HttpContext.Response.WriteAsJsonAsync(new
                    {
                        title = "Too many requests",
                        status = StatusCodes.Status429TooManyRequests
                    }, cancellationToken: token);
                };
            });

            // Devuelve el mismo IServiceCollection para poder encadenar otros registros si hace falta.
            return services;
        }

        /// <summary>
        /// Registra automáticamente por convención todos los handlers CQRS del ensamblado
        /// (clases concretas cuyo nombre termina en <c>Handler</c>) con ciclo de vida <c>Scoped</c>.
        /// </summary>
        public static IServiceCollection AddApplicationHandlers(this IServiceCollection services)
        {
            var handlerTypes = typeof(ServiceCollectionExtensions).Assembly
                .GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && t.Name.EndsWith("Handler", StringComparison.Ordinal));

            foreach (var handlerType in handlerTypes)
            {
                services.AddScoped(handlerType);
            }

            return services;
        }
    }
}
