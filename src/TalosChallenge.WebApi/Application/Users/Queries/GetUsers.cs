using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Common;
using TalosChallenge.WebApi.Database;

namespace TalosChallenge.WebApi.Application.Users.Queries;

public sealed record GetUsersQuery(bool? IsActive, int Page = 1, int PageSize = 10);

public sealed class GetUsersValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1).WithMessage("El número de página debe ser mayor o igual a 1.");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 100).WithMessage("El tamaño de página debe estar entre 1 y 100.");
    }
}

public sealed class GetUsersHandler(AppDbContext db)
{
    public async Task<PagedResult<UserResponse>> HandleAsync(GetUsersQuery query, CancellationToken cancellationToken = default)
    {
        var usersQuery = db.Users.AsNoTracking();

        if (query.IsActive.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.IsActive == query.IsActive.Value);
        }

        var totalCount = await usersQuery.CountAsync(cancellationToken);

        var items = await usersQuery
            .OrderBy(u => u.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(u => new UserResponse(
                u.Id,
                u.Name,
                u.Email,
                u.IsActive,
                u.CreatedAtUtc,
                u.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserResponse>(items, query.Page, query.PageSize, totalCount);
    }
}
