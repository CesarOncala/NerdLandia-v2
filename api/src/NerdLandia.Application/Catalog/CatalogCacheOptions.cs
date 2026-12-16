namespace NerdLandia.Application.Catalog;

public sealed class CatalogCacheOptions
{
    public const string SectionName = "CatalogCache";

    public TimeSpan Trending { get; set; } = TimeSpan.FromMinutes(30);

    public TimeSpan Search { get; set; } = TimeSpan.FromMinutes(10);

    public TimeSpan Details { get; set; } = TimeSpan.FromHours(6);
}
