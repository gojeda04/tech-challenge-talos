using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Infrastructure.Database;
using TalosChallenge.WebApi.Extensions;

namespace TalosChallenge.WebApi.Application.Addresses.Commands;

/// <summary>
/// Comando para eliminar una dirección por su Id.
/// </summary>
public sealed record DeleteAddressCommand(int Id);

/// <summary>
/// Handler CQRS que elimina una dirección existente.
/// </summary>
public sealed class DeleteAddressHandler(AppDbContext db)
{
    public async Task<Result<bool>> HandleAsync(DeleteAddressCommand command, CancellationToken ct = default)
    {
        var address = await db.Addresses.GetByIdAsync(command.Id, ct);

        if (address is null)
        {
            return Result<bool>.Failure(new Error(
                "address.not_found",
                $"No se encontró la dirección con Id {command.Id}.",
                ErrorType.NotFound));
        }

        db.Addresses.Remove(address);
        await db.SaveChangesAsync(ct);

        return Result<bool>.Success(true);
    }
}
