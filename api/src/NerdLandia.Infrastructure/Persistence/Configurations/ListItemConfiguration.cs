using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NerdLandia.Domain.Catalog;
using NerdLandia.Domain.Lists;

namespace NerdLandia.Infrastructure.Persistence;

internal sealed class ListItemConfiguration : IEntityTypeConfiguration<ListItem>
{
    public const string UniqueCatalogIdIndex = "ux_list_items_list_catalog";

    public void Configure(EntityTypeBuilder<ListItem> builder)
    {
        builder.ToTable("list_items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.CatalogId)
            .HasConversion(id => id.ToString(), value => CatalogId.Parse(value))
            .HasMaxLength(CatalogId.MaxLength)
            .IsRequired();
        builder.Property(i => i.Type).HasConversion<string>().HasMaxLength(10);
        builder.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Title).HasMaxLength(ListRules.TitleMaxLength).IsRequired();
        builder.Property(i => i.PosterUrl).HasMaxLength(ListRules.UrlMaxLength);
        builder.Property(i => i.BackdropUrl).HasMaxLength(ListRules.UrlMaxLength);
        builder.Property(i => i.Review).HasMaxLength(ListRules.ReviewMaxLength);
        builder.Property(i => i.Genres).HasColumnType("text[]");

        builder.HasIndex(i => new { i.ListId, i.CatalogId }).IsUnique().HasDatabaseName(UniqueCatalogIdIndex);
        builder.HasIndex(i => i.CatalogId);
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("ck_list_items_rating", "\"Rating\" IS NULL OR (\"Rating\" BETWEEN 1 AND 5)");
            t.HasCheckConstraint("ck_list_items_progress", "\"Progress\" IS NULL OR \"Progress\" >= 0");
        });
    }
}
