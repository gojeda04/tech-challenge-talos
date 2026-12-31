using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Infrastructure.Database;
using TalosChallenge.WebApi.Extensions;

namespace TalosChallenge.WebApi.Application.Users.Commands;

public sealed record DeleteUserCommand(int Id);

public sealed class DeleteUserHandler(AppDbContext db)
{
    public async Task<Result<bool>> HandleAsync(
        DeleteUserCommand command,
        CancellationToken ct = default)
    {
        var user = await db.Users.GetByIdAsync(command.Id, ct);

        if (user is null)
        {
            return Result<bool>.Failure(new Error(
                "user.not_found",
                $"No se encontró el usuario con Id {command.Id}.",
                ErrorType.NotFound));
        }

        var hasAddresses = await db.Addresses
            .AnyAsync(a => a.UserId == command.Id, ct);

        if (hasAddresses)
        {
            return Result<bool>.Failure(new Error(
                "user.has_addresses",
                "No se puede eliminar el usuario porque tiene direcciones asociadas.",
                ErrorType.Conflict));
        }

        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);

        return Result<bool>.Success(true);
    }
}
