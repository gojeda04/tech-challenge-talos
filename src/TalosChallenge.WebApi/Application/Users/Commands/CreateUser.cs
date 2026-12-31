using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Infrastructure.Security;
using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Infrastructure.Database;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Application.Users.Commands;

public sealed record CreateUserCommand(string Name, string Email, string Password)
    : INormalizable<CreateUserCommand>
{
    // La contraseña no se modifica: un espacio puede formar parte de ella.
    public CreateUserCommand Normalize() => this with
    {
        Name = TextNormalizer.Clean(Name),
        Email = TextNormalizer.Email(Email)
    };
}

public sealed class CreateUserValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(120).WithMessage("El nombre no puede superar los 120 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es obligatorio.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.")
            .MaximumLength(180).WithMessage("El email no puede superar los 180 caracteres.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("La contraseña es obligatoria.")
            .MinimumLength(8).WithMessage("La contraseña debe tener al menos 8 caracteres.");
    }
}

public sealed class CreateUserHandler(AppDbContext db)
{
    public async Task<Result<UserResponse>> HandleAsync(CreateUserCommand command, CancellationToken ct = default)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var normalizedName = command.Name.Trim();

        var emailExists = await db.Users
            .AnyAsync(u => u.Email.ToLower() == normalizedEmail, ct);

        if (emailExists)
        {
            return Result<UserResponse>.Failure(new Error(
                "user.email_exists",
                "Ya existe un usuario registrado con ese email.",
                ErrorType.Conflict));
        }

        var (hash, salt) = PasswordHasher.Hash(command.Password);
        var user = new User(normalizedName, normalizedEmail, hash, salt);

        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        return Result<UserResponse>.Success(UserResponse.FromEntity(user));
    }
}
