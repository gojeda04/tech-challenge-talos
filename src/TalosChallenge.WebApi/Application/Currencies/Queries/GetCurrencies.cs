using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Infrastructure.Database;

namespace TalosChallenge.WebApi.Application.Currencies.Queries;

public sealed class GetCurrenciesHandler(AppDbContext db)
{
    public async Task<IReadOnlyList<CurrencyResponse>> HandleAsync(CancellationToken ct = default)
    {
        return await db.Currencies
            .AsNoTracking()
            .OrderBy(c => c.Code)
            .Select(c => CurrencyResponse.FromEntity(c))
            .ToListAsync(ct);
    }
}