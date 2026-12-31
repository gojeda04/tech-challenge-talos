using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Application.Addresses
{
    public sealed record AddressResponse(
        int Id,
        int UserId,
        string Street,
        string City,
        string? State,
        string? ZipCode,
        string Country,
        bool IsDefault,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc
    ) : Response
    {
        public static AddressResponse FromEntity(Address address) => new(
            address.Id,
            address.UserId,
            address.Street,
            address.City,
            address.State,
            address.ZipCode,
            address.Country,
            address.IsDefault,
            address.CreatedAtUtc,
            address.UpdatedAtUtc);
    }
}
