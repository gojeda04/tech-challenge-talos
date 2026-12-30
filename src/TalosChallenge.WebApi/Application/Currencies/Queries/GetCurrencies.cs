using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Database;

namespace TalosChallenge.WebApi.Application.Currencies.Queries;

public sealed class GetCurrenciesHandler(AppDbContext db)
{
    public async Task<IReadOnlyList<CurrencyResponse>> HandleAsync(CancellationToken cancellationToken = default)
    {
        return await db.Currencies
            .AsNoTracking()
            .OrderBy(c => c.Code)
            .Select(c => CurrencyResponse.FromEntity(c))
            .ToListAsync(cancellationToken);
    }
}