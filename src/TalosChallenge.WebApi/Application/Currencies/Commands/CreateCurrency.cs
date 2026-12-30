using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Common;
using TalosChallenge.WebApi.Database;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Application.Currencies.Commands;

public sealed record CreateCurrencyCommand(string Code, string Name, decimal RateToBase);

public sealed class CreateCurrencyValidator : AbstractValidator<CreateCurrencyCommand>
{
    public CreateCurrencyValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("El código es obligatorio.")
            .Length(3).WithMessage("El código debe tener exactamente 3 caracteres (ej. USD, PYG).");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(120).WithMessage("El nombre no puede superar los 120 caracteres.");

        RuleFor(x => x.RateToBase)
            .GreaterThan(0).WithMessage("La tasa debe ser mayor a 0.");
    }
}

public sealed class CreateCurrencyHandler(AppDbContext db)
{
    public async Task<Result<CurrencyResponse>> HandleAsync(CreateCurrencyCommand command, CancellationToken cancellationToken = default)
    {
        var normalizedCode = command.Code.Trim().ToUpperInvariant();

        var exists = await db.Currencies
            .AnyAsync(c => c.Code == normalizedCode, cancellationToken);

        if (exists)
        {
            return Result<CurrencyResponse>.Failure(new Error(
                "currency.code_exists",
                $"Ya existe una moneda registrada con el código {normalizedCode}.",
                ErrorType.Conflict));
        }

        var currency = new Currency(normalizedCode, command.Name, command.RateToBase);

        db.Currencies.Add(currency);
        await db.SaveChangesAsync(cancellationToken);

        return Result<CurrencyResponse>.Success(CurrencyResponse.FromEntity(currency));
    }
}