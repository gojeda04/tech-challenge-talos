using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System.Diagnostics;
using System.Text.Json;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Infrastructure.Audit;

/// <summary>
/// Interceptor de EF Core que registra altas, modificaciones y bajas en un archivo <c>.log</c>
/// en formato JSON Lines, sin crear tabla <c>AuditLogs</c> ni alterar el esquema de la base de datos.
/// Se registra como <c>Scoped</c> porque mantiene estado entre <c>SavingChangesAsync</c> y <c>SavedChangesAsync</c>.
/// </summary>
public sealed class AuditInterceptor(IConfiguration configuration, ILogger<AuditInterceptor> logger) : SaveChangesInterceptor
{
    private static readonly SemaphoreSlim WriteLock = new(1, 1);

    private static readonly HashSet<string> SensitiveProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        "Password",
        "PasswordHash",
        "PasswordSalt"
    };

    private sealed record Cambio(BaseEntity Entidad, string Accion, Dictionary<string, object?> Valores);

    private List<Cambio> _cambios = [];

    private string LogPath => configuration["Audit:LogPath"] is { Length: > 0 } path
        ? path
        : Path.Combine("logs", "audit.log");

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
        {
            _cambios = eventData.Context.ChangeTracker
                .Entries<BaseEntity>()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .Select(e => new Cambio(e.Entity, e.State.ToString(), CapturarValores(e)))
                .ToList();
        }

        return ValueTask.FromResult(result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (_cambios.Count == 0) return result;

        var cambios = _cambios;
        _cambios = [];

        var traceId = Activity.Current?.TraceId.ToString();
        var fechaUtc = DateTime.UtcNow;

        var lines = cambios.Select(c => JsonSerializer.Serialize(new
        {
            FechaUtc = fechaUtc,
            TraceId = traceId,
            Entidad = c.Entidad.GetType().Name,
            EntidadId = c.Entidad.Id,
            c.Accion,
            c.Valores
        }));

        try
        {
            await WriteLinesAsync(lines, CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo escribir la auditoría de {Cantidad} cambios.", cambios.Count);
        }

        return result;
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _cambios = [];
        return Task.CompletedTask;
    }

    public override Task SaveChangesCanceledAsync(
        DbContextEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _cambios = [];
        return Task.CompletedTask;
    }

    private async Task WriteLinesAsync(IEnumerable<string> lines, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(LogPath);
        var directory = Path.GetDirectoryName(fullPath);

        await WriteLock.WaitAsync(cancellationToken);
        try
        {
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            await File.AppendAllLinesAsync(fullPath, lines, cancellationToken);
        }
        finally
        {
            WriteLock.Release();
        }
    }

    private static Dictionary<string, object?> CapturarValores(EntityEntry entry)
    {
        var dict = new Dictionary<string, object?>();

        foreach (var prop in entry.Properties)
        {
            if (prop.Metadata.IsPrimaryKey()) continue;
            if (entry.State == EntityState.Modified && !prop.IsModified) continue;

            var isSensitive = SensitiveProperties.Contains(prop.Metadata.Name);
            dict[prop.Metadata.Name] = new
            {
                Antes = entry.State == EntityState.Added
                    ? null
                    : isSensitive ? "[oculto]" : prop.OriginalValue,
                Despues = entry.State == EntityState.Deleted
                    ? null
                    : isSensitive ? "[oculto]" : prop.CurrentValue
            };
        }

        return dict;
    }
}
