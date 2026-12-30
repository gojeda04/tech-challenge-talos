using TalosChallenge.WebApi.Extensions;

// Crea el builder de la app y carga la configuración (appsettings.json, variables de entorno, etc.).
var builder = WebApplication.CreateBuilder(args);

// Registra los servicios de la aplicación (base de datos SQLite, opciones de API Key y rate limiting).
builder.Services.AddAppServices(builder.Configuration);

// Construye la aplicación con todos los servicios ya configurados.
var app = builder.Build();

// Aplica los middlewares globales (redirección HTTPS, rate limiting y validación de X-API-KEY).
app.UseAppMiddlewares();

// Arranca el servidor web y empieza a escuchar peticiones HTTP.
app.Run();
