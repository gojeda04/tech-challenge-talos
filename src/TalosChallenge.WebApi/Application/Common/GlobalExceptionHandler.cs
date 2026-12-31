using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace TalosChallenge.WebApi.Application.Common;

/// <summary>
/// Manejador global de excepciones que convierte errores en respuestas <see cref="ProblemDetails"/>
/// uniformes sin filtrar stack traces ni detalles de SQL.
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    private const int SqliteConstraintUnique = 2067;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            BadHttpRequestException e =>
                (e.StatusCode, "La petición no es válida."),
            DbUpdateException
            {
                InnerException: SqliteException { SqliteExtendedErrorCode: SqliteConstraintUnique }
            } => (StatusCodes.Status409Conflict, "Ya existe un registro con esos datos."),
            _ => (StatusCodes.Status500InternalServerError, "Ocurrió un error inesperado.")
        };

        // En .NET 10, devolver true suprime el log por defecto del middleware, así que registramos explícitamente.
        if (status >= 500)
        {
            logger.LogError(exception, "Error no controlado en {Method} {Path}", context.Request.Method, context.Request.Path);
        }
        else
        {
            logger.LogWarning(
                "Petición rechazada con {StatusCode} ({ExceptionType}) en {Method} {Path}",
                status,
                exception.GetType().Name,
                context.Request.Method,
                context.Request.Path);
        }

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title
            }
        });
    }
}
