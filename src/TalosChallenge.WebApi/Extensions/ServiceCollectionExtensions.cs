using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Auth;
using TalosChallenge.WebApi.Database;

namespace TalosChallenge.WebApi.Extensions
{
    /// <summary>
    /// Métodos de extensión para registrar los servicios de la app en el contenedor de dependencias.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registra la base de datos y las configuraciones principales que usa toda la API.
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

            // Devuelve el mismo IServiceCollection para poder encadenar otros registros si hace falta.
            return services;
        }
    }
}
