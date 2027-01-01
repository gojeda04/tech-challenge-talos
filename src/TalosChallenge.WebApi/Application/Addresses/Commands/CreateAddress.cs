using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Domain.Entities;
using TalosChallenge.WebApi.Infrastructure.Database;

namespace TalosChallenge.WebApi.Application.Addresses.Commands
{
    /// <summary>
    /// Body del endpoint POST /users/{userId}/addresses (el UserId viene en la ruta).
    /// </summary>
    public sealed record CreateAddressRequest(
        string Street,
        string City,
        string Country,
        string? State = null,
        string? ZipCode = null,
        bool IsDefault = false) : INormalizable<CreateAddressRequest>
    {
        public CreateAddressRequest Normalize() => this with
        {
            Street = TextNormalizer.Clean(Street),
            City = TextNormalizer.Clean(City), 
            Country = TextNormalizer.Clean(Country),
            State = string.IsNullOrWhiteSpace(State) ? null : TextNormalizer.Clean(State),
            ZipCode = string.IsNullOrWhiteSpace(ZipCode) ? null : TextNormalizer.Clean(ZipCode)
        };
    }

    public sealed record CreateAddressCommand(
        int UserId,
        string Street,
        string City,
        string Country,
        string? State,
        string? ZipCode,
        bool IsDefault);

    public sealed class CreateAddressValidator : AbstractValidator<CreateAddressRequest>
    {
        public CreateAddressValidator()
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

    public sealed class CreateAddressHandler(AppDbContext db)
    {
        public async Task<Result<AddressResponse>> HandleAsync(CreateAddressCommand command, CancellationToken ct = default)
        {
            var userExists = await db.Users.AnyAsync(u => u.Id == command.UserId, ct);
            if (!userExists)
            {
                return Result<AddressResponse>.Failure(new Error(
                    "user.not_found",
                    $"No existe un usuario con Id {command.UserId}.",
                    ErrorType.NotFound));
            }

            if (command.IsDefault)
            {
                var currentDefaults = await db.Addresses
                    .Where(a => a.UserId == command.UserId && a.IsDefault)
                    .ToListAsync(ct);

                foreach (var existing in currentDefaults)
                {
                    existing.SetDefault(false);
                }
            }

            var address = new Address(
                command.UserId,
                command.Street.Trim(),
                command.City.Trim(),
                command.Country.Trim(),
                string.IsNullOrWhiteSpace(command.State) ? null : command.State.Trim(),
                string.IsNullOrWhiteSpace(command.ZipCode) ? null : command.ZipCode.Trim(),
                command.IsDefault);

            db.Addresses.Add(address);
            await db.SaveChangesAsync(ct);

            return Result<AddressResponse>.Success(AddressResponse.FromEntity(address));
        }
    }
}
