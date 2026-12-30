using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Auth;
using TalosChallenge.WebApi.Common;
using TalosChallenge.WebApi.Database;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Application.Users.Commands;

public sealed record CreateUserCommand(string Name, string Email, string Password);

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
    public async Task<Result<UserResponse>> HandleAsync(CreateUserCommand command, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var normalizedName = command.Name.Trim();

        var emailExists = await db.Users
            .AnyAsync(u => u.Email.ToLower() == normalizedEmail, cancellationToken);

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
        await db.SaveChangesAsync(cancellationToken);

        return Result<UserResponse>.Success(UserResponse.FromEntity(user));
    }
}
