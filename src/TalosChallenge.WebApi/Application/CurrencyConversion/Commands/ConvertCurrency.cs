using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Infrastructure.Database;

namespace TalosChallenge.WebApi.Application.CurrencyConversion.Commands;

public sealed record ConvertCurrencyQuery(string FromCurrencyCode, string ToCurrencyCode, decimal Amount)
    : INormalizable<ConvertCurrencyQuery>
{
    public ConvertCurrencyQuery Normalize() => this with
    {
        FromCurrencyCode = TextNormalizer.Code(FromCurrencyCode),
        ToCurrencyCode = TextNormalizer.Code(ToCurrencyCode)
    };
}


public sealed class ConvertCurrencyValidator : AbstractValidator<ConvertCurrencyQuery>
{
    public const decimal MaxAmount = 1_000_000_000_000m;

    public ConvertCurrencyValidator()
    {
        RuleFor(x => x.FromCurrencyCode)
            .NotEmpty().WithMessage("La moneda de origen es obligatoria.")
            .Matches(@"^\s*[A-Za-z]{3}\s*$").WithMessage("El código de moneda de origen debe tener 3 letras ISO (ej. USD, PYG).");

        RuleFor(x => x.ToCurrencyCode)
            .NotEmpty().WithMessage("La moneda de destino es obligatoria.")
            .Matches(@"^\s*[A-Za-z]{3}\s*$").WithMessage("El código de moneda de destino debe tener 3 letras ISO (ej. USD, PYG).");

        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("El monto a convertir debe ser mayor a 0.")
            .LessThanOrEqualTo(MaxAmount).WithMessage($"El monto no puede superar {MaxAmount}.");
    }
}

public sealed class ConvertCurrencyHandler(AppDbContext db)
{
    public async Task<CurrencyConversionResponse?> Handle(ConvertCurrencyQuery q, CancellationToken ct)
    {
        var fromCode = q.FromCurrencyCode.Trim().ToUpperInvariant();
        var toCode = q.ToCurrencyCode.Trim().ToUpperInvariant();

        var rates = await db.Currencies.AsNoTracking()
            .Where(c => c.Code == fromCode || c.Code == toCode)
            .ToDictionaryAsync(c => c.Code, c => c.RateToBase, ct);

        if (!rates.TryGetValue(fromCode, out var fromRate) ||
            !rates.TryGetValue(toCode, out var toRate))
            return null;

        var montoBase = q.Amount * fromRate;
        var converted = Math.Round(montoBase / toRate, 6);

        return new CurrencyConversionResponse(fromCode, toCode, q.Amount, converted);
    }
}
