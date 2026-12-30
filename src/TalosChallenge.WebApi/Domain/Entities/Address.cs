namespace TalosChallenge.WebApi.Domain.Entities;

public sealed class Address : BaseEntity
{
    public int UserId { get; private set; }
    public string Street { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string? State { get; private set; }
    public string? ZipCode { get; private set; }
    public string Country { get; private set; } = string.Empty;
    public bool IsDefault { get; private set; }

    public User User { get; private set; } = null!;

    private Address() { } // Requerido por EF Core

    public Address(
        int userId,
        string street,
        string city,
        string country,
        string? state = null,
        string? zipCode = null,
        bool isDefault = false)
    {
        UserId = userId;
        Street = street;
        City = city;
        Country = country;
        State = state;
        ZipCode = zipCode;
        IsDefault = isDefault;
    }

    public void Update(
        string street,
        string city,
        string country,
        string? state,
        string? zipCode,
        bool isDefault)
    {
        Street = street;
        City = city;
        Country = country;
        State = state;
        ZipCode = zipCode;
        IsDefault = isDefault;
    }

    public void SetDefault(bool isDefault) => IsDefault = isDefault;
}