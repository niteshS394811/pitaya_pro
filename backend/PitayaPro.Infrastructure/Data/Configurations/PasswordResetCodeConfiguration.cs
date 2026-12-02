using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PitayaPro.Core.Identity;

namespace PitayaPro.Infrastructure.Data.Configurations;

public class PasswordResetCodeConfiguration : IEntityTypeConfiguration<PasswordResetCode>
{
    public void Configure(EntityTypeBuilder<PasswordResetCode> b)
    {
        b.HasKey(c => c.Id);

        // At most one active code per user - a new request replaces the old one.
        b.HasIndex(c => c.UserId).IsUnique();

        b.Property(c => c.CodeHash).IsRequired();

        b.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
