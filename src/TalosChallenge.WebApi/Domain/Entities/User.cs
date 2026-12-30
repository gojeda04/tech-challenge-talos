namespace TalosChallenge.WebApi.Domain.Entities;

public sealed class User : BaseEntity
{
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public byte[] PasswordHash { get; private set; } = [];
    public byte[] PasswordSalt { get; private set; } = [];
    public bool IsActive { get; private set; } = true;

    public ICollection<Address> Addresses { get; private set; } = [];

    private User() { } // Requerido por EF Core

    public User(string name, string email, byte[] passwordHash, byte[] passwordSalt)
    {
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        PasswordSalt = passwordSalt;
    }

    public void Update(string name, string email, bool isActive)
    {
        Name = name;
        Email = email;
        IsActive = isActive;
    }

    public void ChangePassword(byte[] newHash, byte[] newSalt)
    {
        PasswordHash = newHash;
        PasswordSalt = newSalt;
    }

    public void Deactivate() => IsActive = false;
}