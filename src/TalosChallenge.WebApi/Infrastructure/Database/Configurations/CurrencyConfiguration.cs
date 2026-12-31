using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Infrastructure.Database.Configurations;

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedOnAdd();
        
        builder.Property(c => c.Name).HasMaxLength(120).IsRequired();
        
        builder.Property(c => c.Code).HasMaxLength(3).IsRequired();
        builder.HasIndex(c => c.Code).IsUnique();

        builder.Property(c => c.RateToBase).HasPrecision(18, 6).IsRequired();

        var seedDate = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);
        builder.HasData(
            new { Id = 1, Code = "PYG", Name = "Guaraní Paraguayo", RateToBase = 1m, CreatedAtUtc = seedDate },
            new { Id = 2, Code = "USD", Name = "Dólar Estadounidense", RateToBase = 6000m, CreatedAtUtc = seedDate },
            new { Id = 3, Code = "EUR", Name = "Euro", RateToBase = 6500m, CreatedAtUtc = seedDate },
            new { Id = 4, Code = "BRL", Name = "Real Brasileño", RateToBase = 1100m, CreatedAtUtc = seedDate },
            new { Id = 5, Code = "ARS", Name = "Peso Argentino", RateToBase = 3.5m, CreatedAtUtc = seedDate }
        );
    }
}
