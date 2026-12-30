using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Common;
using TalosChallenge.WebApi.Database;

namespace TalosChallenge.WebApi.Application.Addresses.Queries;

/// <summary>
/// Query para listar las direcciones asociadas a un usuario.
/// </summary>
public sealed record GetAddressesByUserIdQuery(int UserId);

/// <summary>
/// Handler CQRS que obtiene las direcciones de un usuario (devuelve 404 si el usuario no existe).
/// </summary>
public sealed class GetAddressesByUserIdHandler(AppDbContext db)
{
    public async Task<Result<IReadOnlyList<AddressResponse>>> HandleAsync(
        GetAddressesByUserIdQuery query, 
        CancellationToken cancellationToken = default)
    {
        var userExists = await db.Users
            .AnyAsync(u => u.Id == query.UserId, cancellationToken);

        if (!userExists)
        {
            return Result<IReadOnlyList<AddressResponse>>.Failure(new Error(
                "user.not_found",
                $"No existe un usuario con Id {query.UserId}.",
                ErrorType.NotFound));
        }

        var addresses = await db.Addresses
            .AsNoTracking()
            .Where(a => a.UserId == query.UserId)
            .OrderByDescending(a => a.IsDefault)
            .ThenBy(a => a.Id)
            .Select(a => AddressResponse.FromEntity(a))
            .ToListAsync(cancellationToken);

        return Result<IReadOnlyList<AddressResponse>>.Success(addresses);
    }
}
