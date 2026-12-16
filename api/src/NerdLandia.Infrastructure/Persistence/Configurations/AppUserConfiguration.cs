using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NerdLandia.Application.Users;
using NerdLandia.Infrastructure.Identity;

namespace NerdLandia.Infrastructure.Persistence;

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.Property(u => u.DisplayName).HasMaxLength(UserRules.DisplayNameMax).IsRequired();
        builder.Property(u => u.AvatarUrl).HasMaxLength(UserRules.AvatarUrlMax);
        builder.Property(u => u.SteamId).HasMaxLength(20);
    }
}
