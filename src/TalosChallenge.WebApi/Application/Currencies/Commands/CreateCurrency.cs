using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Infrastructure.Database;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Application.Currencies.Commands;

public sealed record CreateCurrencyCommand(string Code, string Name, decimal RateToBase)
    : INormalizable<CreateCurrencyCommand>
{
    public CreateCurrencyCommand Normalize() => this with
    {
        Code = TextNormalizer.Code(Code),
        Name = TextNormalizer.Clean(Name)
    };
}

public sealed class CreateCurrencyValidator : AbstractValidator<CreateCurrencyCommand>
{
    public const decimal MinRate = 0.000001m;
    public const decimal MaxRate = 1_000_000_000m;

    public CreateCurrencyValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("El código es obligatorio.")
            .Matches(@"^\s*[A-Za-z]{3}\s*$").WithMessage("El código debe tener exactamente 3 letras ISO (ej. USD, PYG).");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(120).WithMessage("El nombre no puede superar los 120 caracteres.");

        RuleFor(x => x.RateToBase)
            .InclusiveBetween(MinRate, MaxRate)
            .WithMessage($"La tasa debe estar entre {MinRate} y {MaxRate}.");
    }
}

public sealed class CreateCurrencyHandler(AppDbContext db)
{
    public async Task<Result<CurrencyResponse>> HandleAsync(CreateCurrencyCommand command, CancellationToken ct = default)
    {
        var normalizedCode = command.Code.Trim().ToUpperInvariant();

        var exists = await db.Currencies
            .AnyAsync(c => c.Code == normalizedCode, ct);

        if (exists)
        {
            return Result<CurrencyResponse>.Failure(new Error(
                "currency.code_exists",
                $"Ya existe una moneda registrada con el código {normalizedCode}.",
                ErrorType.Conflict));
        }

        var currency = new Currency(normalizedCode, command.Name, command.RateToBase);

        db.Currencies.Add(currency);
        await db.SaveChangesAsync(ct);

        return Result<CurrencyResponse>.Success(CurrencyResponse.FromEntity(currency));
    }
}