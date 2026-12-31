using TalosChallenge.WebApi.Endpoints;
using TalosChallenge.WebApi.Extensions;

// Crea el builder de la app y carga la configuración (appsettings.json, variables de entorno, etc.).
var builder = WebApplication.CreateBuilder(args);

// Limita el tamaño máximo del body de las peticiones a 1 MB para evitar payloads excesivos.
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 1 * 1024 * 1024;
});

// Registra los servicios de la aplicación (SQLite, API Key, ProblemDetails, FluentValidation, handlers y rate limiting).
builder.Services.AddAppServices(builder.Configuration);

// Construye la aplicación con todos los servicios ya configurados.
var app = builder.Build();

// Aplica los middlewares globales (manejo de excepciones, HSTS, HTTPS, security headers, rate limiting y X-API-KEY).
app.UseAppMiddlewares();

// Mapea los endpoints de Users y Addresses.
app.MapUsersEndpoints();
app.MapAddressesEndpoints();
app.MapCurrenciesEndpoints();
app.MapCurrencyConversionEndpoints();

// Arranca el servidor web y empieza a escuchar peticiones HTTP.
app.Run(); 

//Exponer Program para pruebas de IntegraciónebApi
public partial class Program { }