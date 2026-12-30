using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Common;
using TalosChallenge.WebApi.Database;

namespace TalosChallenge.WebApi.Application.Users.Queries;

public sealed record GetUserByIdQuery(int Id);

public sealed class GetUserByIdHandler(AppDbContext db)
{
    public async Task<Result<UserResponse>> HandleAsync(
        GetUserByIdQuery query,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == query.Id)
            .Select(u => new UserResponse(
                u.Id,
                u.Name,
                u.Email,
                u.IsActive,
                u.CreatedAtUtc,
                u.UpdatedAtUtc))
            .FirstOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return Result<UserResponse>.Failure(new Error(
                "user.not_found",
                $"No se encontró el usuario con Id {query.Id}.",
                ErrorType.NotFound));
        }

        return Result<UserResponse>.Success(user);
    }
}
