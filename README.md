# TalosChallenge WebApi

API REST construida con **.NET 10 Minimal APIs**, **EF Core + SQLite**, **CQRS ligero** y **FluentValidation**, protegida con autenticación por **`X-API-KEY`** y **rate limiting** global.

## Características principales

- **Users (`/users`)**: CRUD completo con paginación y filtro por `isActive`. Las contraseñas se almacenan hasheadas (`PasswordHasher`) y nunca se exponen en las respuestas.
- **Addresses (`/users/{userId}/addresses` y `/addresses/{id}`)**: CRUD completo asociado a usuarios, manteniendo una única dirección principal (`isDefault`) por usuario.
- **Currencies (`/currencies`)**: listado y alta de monedas con código ISO de 3 letras (único, normalizado a mayúsculas) y datos semilla (`PYG`, `USD`, `EUR`, `BRL`, `ARS`).
- **Currency Conversion (`/currency/convert`)**: conversión entre dos monedas existentes usando `RateToBase` con redondeo a 6 decimales.
- **Seguridad y resiliencia**:
  - Autenticación mediante header **`X-API-KEY`** comparando hashes **SHA-256** en tiempo constante (`CryptographicOperations.FixedTimeEquals`), con *fail-fast* en startup si falta `ApiKey:Key`.
  - Sanitización y normalización de formato (`TextNormalizer`, `INormalizable<T>`) antes de validar con FluentValidation, y rechazo de campos JSON no previstos (`UnmappedMemberHandling.Disallow`).
  - **Rate Limiting** global de ventana fija por IP (`60` req / `60` s por defecto) con header `Retry-After` en respuestas `429`.
  - Manejador global de excepciones (`GlobalExceptionHandler : IExceptionHandler`) que devuelve `ProblemDetails` uniforme con `traceId`, mapea conflictos `UNIQUE` de SQLite (`2067`) a `409 Conflict` y registra errores sin filtrar detalles internos.
  - Headers de seguridad (`SecurityHeadersMiddleware`), `HSTS` fuera de *Development*, `UseStatusCodePages()` y límite de payload de `64 KB`.
- **Observabilidad y auditoría**:
  - Endpoint **`GET /health`** (excluido de `X-API-KEY`) que verifica conectividad con SQLite (`200 Healthy` / `503 Unhealthy`).
  - Logging estructurado con `IncludeScopes: true` (`TraceId` correlacionado con los errores).
  - Auditoría automática en archivo JSON Lines (**`logs/audit.log`**) mediante `AuditInterceptor` (sin tabla `AuditLogs` ni migración extra), ocultando propiedades sensibles (`PasswordHash`, `PasswordSalt`) como `"[oculto]"`.
- **Automatización y CI**:
  - GitHub Actions (`ci.yml`): build y tests en `pull_request` y `push` hacia `dev` y `main`.
  - Sincronización automática de labels de estado y tablero de GitHub Projects (`issue-status-labels.yml`).

## Estructura del proyecto

```text
src/TalosChallenge.WebApi/
├── Program.cs
├── Endpoints/
│   ├── UsersEndpoints.cs
│   ├── AddressesEndpoints.cs
│   ├── CurrenciesEndpoints.cs
│   └── CurrencyConversionEndpoints.cs
├── Application/
│   ├── Common/               # PagedResult, Response, Result, ResultExtensions, ValidationFilter
│   ├── Users/                # Commands, Queries, UserResponse
│   ├── Addresses/            # Commands, Queries, AddressResponse
│   ├── Currencies/           # Commands, Queries, CurrencyResponse
│   └── CurrencyConversion/   # Commands, CurrencyConversionResponse
├── Domain/
│   └── Entities/             # BaseEntity, User, Address, Currency
├── Infrastructure/
│   ├── Audit/                # AuditInterceptor (auditoría en logs/audit.log)
│   ├── Database/             # AppDbContext, Configurations, Migrations
│   ├── Health/               # DatabaseHealthCheck (/health)
│   └── Security/             # ApiKeyMiddleware, ApiKeyOptions, PasswordHasher, SecurityHeadersMiddleware
├── Extensions/               # DbSetExtensions, ServiceCollectionExtensions, WebApplicationExtensions
└── http/                     # Colección de requests .http + http-client.env.json

tests/TalosChallenge.Tests/
├── Infrastructure/           # CustomWebApplicationFactory (SQLite en memoria)
├── Middleware/               # RateLimitingTests
├── Users/                    # UsersEndpointsTests
├── Addresses/                # AddressesEndpointsTests
├── Currencies/               # CurrenciesEndpointsTests
└── CurrencyConversion/       # CurrencyConversionEndpointsTests
```

## Requisitos previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- *(Opcional)* `dotnet-ef` para aplicar migraciones manualmente:
  ```powershell
  dotnet tool install --global dotnet-ef
  ```

## Configuración

En `src/TalosChallenge.WebApi/appsettings.json`:

```json
{
  "ConnectionStrings": { "DefaultConnection": "Data Source=talos.db" },
  "ApiKey": {
    "Key": "API-KEY-TEST"
  },
  "RateLimiting": {
    "PermitLimit": 60,
    "WindowSeconds": 60
  }
}
```

> **Nota de seguridad:** para entornos reales/producción, configura `ApiKey__Key` mediante variables de entorno o `dotnet user-secrets` en lugar de mantener una clave fija en `appsettings.json`.

## Cómo ejecutar la API

```powershell
# 1. Restaurar dependencias y aplicar migraciones SQLite
dotnet restore
dotnet ef database update --project src/TalosChallenge.WebApi

# 2. Iniciar la API
dotnet run --project src/TalosChallenge.WebApi
```

Por defecto escucha en:
- HTTP: `http://localhost:5284`
- HTTPS: `https://localhost:7275`
- Documentación interactiva (**Scalar UI**, solo en *Development*): `http://localhost:5284/scalar/v1`
- Especificación OpenAPI JSON: `http://localhost:5284/openapi/v1.json`

### Autenticación

Todos los endpoints requieren el header:

```http
X-API-KEY: API-KEY-TEST
```

- Sin header o con clave inválida → `401 Unauthorized`.
- Al superar el límite de peticiones → `429 Too Many Requests` (con header `Retry-After`).

## Endpoints disponibles

### Users
| Método | Ruta | Descripción | Respuestas |
| :--- | :--- | :--- | :--- |
| `POST` | `/users` | Crea un usuario | `201`, `400`, `401`, `409` |
| `GET` | `/users?isActive=&page=1&pageSize=10` | Lista usuarios paginados | `200`, `400`, `401` |
| `GET` | `/users/{id}` | Obtiene un usuario por Id | `200`, `401`, `404` |
| `PUT` | `/users/{id}` | Actualiza un usuario | `200`, `400`, `401`, `404`, `409` |
| `DELETE` | `/users/{id}` | Elimina un usuario (sin direcciones asociadas) | `204`, `401`, `404`, `409` |

### Addresses
| Método | Ruta | Descripción | Respuestas |
| :--- | :--- | :--- | :--- |
| `POST` | `/users/{userId}/addresses` | Crea una dirección para un usuario | `201`, `400`, `401`, `404` |
| `GET` | `/users/{userId}/addresses` | Lista las direcciones de un usuario | `200`, `401`, `404` |
| `PUT` | `/addresses/{id}` | Actualiza una dirección | `200`, `400`, `401`, `404` |
| `DELETE` | `/addresses/{id}` | Elimina una dirección | `204`, `401`, `404` |

### Currencies
| Método | Ruta | Descripción | Respuestas |
| :--- | :--- | :--- | :--- |
| `GET` | `/currencies` | Lista todas las monedas ordenadas por código | `200`, `401` |
| `POST` | `/currencies` | Registra una nueva moneda | `201`, `400`, `401`, `409` |

#### Monedas semilla
| Code | Name | RateToBase |
| :--- | :--- | ---: |
| `PYG` | Guaraní Paraguayo | `1` |
| `USD` | Dólar Estadounidense | `6000` |
| `EUR` | Euro | `6500` |
| `BRL` | Real Brasileño | `1100` |
| `ARS` | Peso Argentino | `3.5` |

### Currency Conversion
| Método | Ruta | Descripción | Respuestas |
| :--- | :--- | :--- | :--- |
| `POST` | `/currency/convert` | Convierte un monto entre dos monedas | `200`, `400`, `401`, `404` |

Ejemplo de request:
```json
{
  "fromCurrencyCode": "USD",
  "toCurrencyCode": "PYG",
  "amount": 100
}
```

Ejemplo de response:
```json
{
  "fromCurrency": "USD",
  "toCurrency": "PYG",
  "originalAmount": 100,
  "convertedAmount": 600000
}
```

## Pruebas manuales (`.http`)

Dentro de `src/TalosChallenge.WebApi/http/` encontrarás archivos listos para Visual Studio, Rider o REST Client en VS Code:
- `http-client.env.json` (entorno `dev` con `host` y `apiKey`)
- `auth.http`
- `users.http`
- `addresses.http`
- `currencies.http`
- `currency-conversion.http`

## Tests automatizados

Los tests de integración usan **`WebApplicationFactory<Program>` + SQLite en memoria** para validar los endpoints, reglas de FluentValidation, índices únicos, autenticación `X-API-KEY` y rate limiting de forma aislada.

```powershell
dotnet test
```

## Decisiones técnicas destacadas

- **Vertical Slices + CQRS ligero**: cada feature agrupa sus Commands, Queries, Validators y Handlers sin sobrecarga de MediatR.
- **Registro automático de handlers**: `AddApplicationHandlers()` escanea el ensamblado y registra toda clase concreta `*Handler` como `Scoped` (igual que FluentValidation con `AddValidatorsFromAssembly`).
- **Extensiones reutilizables**: `DbSetExtensions.GetByIdAsync<TEntity>` y `ValidationFilter<TRequest>` eliminan código repetido en handlers y endpoints.
- **Patrón `Result<T>`**: respuestas de negocio explícitas mapeadas a `ProblemDetails` estándar mediante `ResultExtensions.ToProblem()`.

## Mejoras futuras

- Rotación de claves y una API Key por cliente.
- Autenticación de usuarios con roles y permisos (JWT u OAuth).
- Envío de logs y métricas a un sistema central (OpenTelemetry / Seq / Application Insights).
- Restricciones `CHECK` en SQLite para longitudes máximas y migración de auditoría a almacenamiento persistente si el volumen lo requiere.
