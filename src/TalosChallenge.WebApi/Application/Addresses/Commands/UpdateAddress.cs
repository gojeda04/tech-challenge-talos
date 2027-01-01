using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Infrastructure.Database;
using TalosChallenge.WebApi.Extensions;

namespace TalosChallenge.WebApi.Application.Addresses.Commands;

/// <summary>
/// Body del endpoint <c>PUT /addresses/{id}</c>.
/// </summary>
public sealed record UpdateAddressRequest(
    string Street,
    string City,
    string Country,
    string? State = null,
    string? ZipCode = null,
    bool IsDefault = false) : INormalizable<UpdateAddressRequest>
{
    public UpdateAddressRequest Normalize() => this with
    {
        Street = TextNormalizer.Clean(Street),
        City = TextNormalizer.Clean(City),
        Country = TextNormalizer.Clean(Country),
        State = string.IsNullOrWhiteSpace(State) ? null : TextNormalizer.Clean(State),
        ZipCode = string.IsNullOrWhiteSpace(ZipCode) ? null : TextNormalizer.Clean(ZipCode)
    };
}

/// <summary>
/// Comando para actualizar una dirección existente.
/// </summary>
public sealed record UpdateAddressCommand(
    int Id,
    string Street,
    string City,
    string Country,
    string? State,
    string? ZipCode,
    bool IsDefault);

/// <summary>
/// Validador FluentValidation para <see cref="UpdateAddressCommand"/>.
/// </summary>
public sealed class UpdateAddressValidator : AbstractValidator<UpdateAddressRequest>
{
    public UpdateAddressValidator()
    {
        RuleFor(x => x.Street)
            .NotEmpty().WithMessage("La calle es obligatoria.")
            .MaximumLength(200).WithMessage("La calle no puede superar los 200 caracteres.");

        RuleFor(x => x.City)
            .NotEmpty().WithMessage("La ciudad es obligatoria.")
            .MaximumLength(100).WithMessage("La ciudad no puede superar los 100 caracteres.");

        RuleFor(x => x.Country)
            .NotEmpty().WithMessage("El país es obligatorio.")
            .MaximumLength(100).WithMessage("El país no puede superar los 100 caracteres.");

        RuleFor(x => x.State)
            .MaximumLength(100).WithMessage("El estado/provincia no puede superar los 100 caracteres.")
            .When(x => x.State is not null);

        RuleFor(x => x.ZipCode)
            .MaximumLength(20).WithMessage("El código postal no puede superar los 20 caracteres.")
            .When(x => x.ZipCode is not null);
    }
}

/// <summary>
/// Handler CQRS que actualiza una dirección y asegura una sola dirección principal por usuario.
/// </summary>
public sealed class UpdateAddressHandler(AppDbContext db)
{
    public async Task<Result<AddressResponse>> HandleAsync(UpdateAddressCommand command, CancellationToken ct = default)
    {
        var address = await db.Addresses.GetByIdAsync(command.Id, ct);

        if (address is null)
        {
            return Result<AddressResponse>.Failure(new Error(
                "address.not_found",
                $"No se encontró la dirección con Id {command.Id}.",
                ErrorType.NotFound));
        }

        // Si pasa a ser la dirección principal, desmarca las demás del mismo usuario.
        if (command.IsDefault && !address.IsDefault)
        {
            var currentDefaults = await db.Addresses
                .Where(a => a.UserId == address.UserId && a.IsDefault && a.Id != address.Id)
                .ToListAsync(ct);

            foreach (var existing in currentDefaults)
            {
                existing.SetDefault(false);
            }
        }

        address.Update(
            command.Street.Trim(),
            command.City.Trim(),
            command.Country.Trim(),
            string.IsNullOrWhiteSpace(command.State) ? null : command.State.Trim(),
            string.IsNullOrWhiteSpace(command.ZipCode) ? null : command.ZipCode.Trim(),
            command.IsDefault);

        await db.SaveChangesAsync(ct);

        return Result<AddressResponse>.Success(AddressResponse.FromEntity(address));
    }
}
