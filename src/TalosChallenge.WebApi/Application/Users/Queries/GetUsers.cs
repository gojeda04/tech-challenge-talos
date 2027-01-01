using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Infrastructure.Database;

namespace TalosChallenge.WebApi.Application.Users.Queries;

public sealed record GetUsersQuery(bool? IsActive);

public sealed class GetUsersHandler(AppDbContext db)
{
    public async Task<IReadOnlyList<UserResponse>> HandleAsync(GetUsersQuery query, CancellationToken ct = default)
    {
        var usersQuery = db.Users.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.IsActive == query.IsActive.Value);
        }

        var totalCount = await usersQuery.CountAsync(ct);

        return await usersQuery
            .OrderBy(u => u.Id)
            .Select(u => new UserResponse(
                u.Id,
                u.Name,
                u.Email,
                u.IsActive,
                u.CreatedAtUtc,
                u.UpdatedAtUtc))
            .ToListAsync(ct);
    }
}
