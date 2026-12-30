using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Extensions;

/// <summary>
/// Métodos de extensión reutilizables para consultas comunes sobre <see cref="DbSet{TEntity}"/>.
/// </summary>
public static class DbSetExtensions
{
    /// <summary>
    /// Busca una entidad que herede de <see cref="BaseEntity"/> por su <c>Id</c>,
    /// o devuelve <c>null</c> si no existe.
    /// </summary>
    public static Task<TEntity?> GetByIdAsync<TEntity>(
        this DbSet<TEntity> dbSet,
        int id,
        CancellationToken cancellationToken = default)
        where TEntity : BaseEntity
    {
        return dbSet.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }
}
