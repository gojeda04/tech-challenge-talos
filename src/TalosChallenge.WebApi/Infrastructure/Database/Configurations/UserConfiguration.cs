using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Infrastructure.Database.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).ValueGeneratedOnAdd();
        
        builder.Property(u => u.Name).HasMaxLength(120).IsRequired();
        
        builder.Property(u => u.Email).HasMaxLength(180).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();

        builder.Property(u => u.PasswordHash).HasMaxLength(32).IsRequired();
        builder.Property(u => u.PasswordSalt).HasMaxLength(16).IsRequired();
    }
}