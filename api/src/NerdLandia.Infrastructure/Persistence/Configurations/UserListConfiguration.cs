using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NerdLandia.Domain.Lists;
using NerdLandia.Infrastructure.Identity;

namespace NerdLandia.Infrastructure.Persistence;

internal sealed class UserListConfiguration : IEntityTypeConfiguration<UserList>
{
    public const string UniqueNameIndex = "ux_user_lists_owner_name";

    public void Configure(EntityTypeBuilder<UserList> builder)
    {
        builder.ToTable("user_lists");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Name).HasMaxLength(ListRules.NameMaxLength).IsRequired();
        builder.Property(l => l.NormalizedName).HasMaxLength(ListRules.NameMaxLength).IsRequired();
        builder.Property(l => l.Description).HasMaxLength(ListRules.DescriptionMaxLength);
        builder.Property(l => l.Kind).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(l => new { l.OwnerId, l.NormalizedName }).IsUnique().HasDatabaseName(UniqueNameIndex);

        // At most one "Favoritos" list per user.
        builder.HasIndex(l => l.OwnerId)
            .IsUnique()
            .HasFilter("\"Kind\" = 'Favorites'")
            .HasDatabaseName("ux_user_lists_owner_favorites");

        builder.HasOne<AppUser>().WithMany().HasForeignKey(l => l.OwnerId).OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(l => l.Items).WithOne().HasForeignKey(i => i.ListId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(l => l.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
