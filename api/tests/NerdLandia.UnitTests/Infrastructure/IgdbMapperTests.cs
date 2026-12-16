using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;
using NerdLandia.Infrastructure.Catalog.Igdb;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class IgdbMapperTests
{
    private const string ImageBase = "https://images.igdb.com/igdb/image/upload/";
    private readonly IgdbMapper _mapper = new(ImageBase, new FakeTimeProvider(new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero)));

    private static List<IgdbGame> Load(string fixture) => JsonSerializer.Deserialize<List<IgdbGame>>(Fixtures.Read(fixture), IgdbClient.Json)!;

    private CatalogDetailsDto Botw() => _mapper.ToDetails(Load("igdb/game_7346.json")[0])!;

    [Fact]
    public void Details_map_core_fields()
    {
        var details = Botw();

        details.Id.ShouldBe("game:7346");
        details.Source.ShouldBe(MediaSource.Igdb);
        details.Type.ShouldBe(MediaType.Game);
        details.Title.ShouldBe("The Legend of Zelda: Breath of the Wild");
        details.Overview!.ShouldStartWith("The Legend of Zelda: Breath of the Wild is the first 3D open-world game");
        details.ReleaseDate.ShouldBe("2017-03-03");
        details.OverviewLanguage.ShouldBe("en");
        details.ReleaseYear.ShouldBe(2017);
        details.Rating.ShouldBe(9.5);
        details.Genres.ShouldBe(["Quebra-cabeça", "Aventura"]);
        details.Platforms.ShouldBe(["Wii U", "Nintendo Switch"]);
        details.Status.ShouldBe("Released");
        details.Tagline.ShouldBeNull();
        details.RuntimeMinutes.ShouldBeNull();
        details.Seasons.ShouldBeNull();
    }

    [Fact]
    public void Details_map_cover_banner_and_image_galleries()
    {
        var details = Botw();

        details.PosterUrl.ShouldBe($"{ImageBase}t_cover_big/co3p2d.jpg");
        details.BackdropUrl.ShouldBe($"{ImageBase}t_1080p/ak6iozckwj322sjmxqd4.jpg");
        details.Images.Posters.ShouldBe([details.PosterUrl!]);
        details.Images.Backdrops.Count.ShouldBe(12);
        details.Images.Backdrops.ShouldAllBe(u => u.StartsWith(ImageBase + "t_1080p/"));
        details.Images.Screenshots.Count.ShouldBe(9);
        details.Images.Screenshots[0].ShouldBe($"{ImageBase}t_screenshot_big/sckj69.jpg");
    }

    [Fact]
    public void Details_map_developers_before_publishers_with_logos()
    {
        var companies = Botw().Companies;

        companies.Count.ShouldBe(2);
        companies[0].ShouldBe(new CompanyDto("Nintendo EPD Production Group No. 3", $"{ImageBase}t_logo_med/cl8cp.jpg", CompanyRole.Developer));
        companies[1].ShouldBe(new CompanyDto("Nintendo", $"{ImageBase}t_logo_med/cl8bi.jpg", CompanyRole.Publisher));
    }

    [Fact]
    public void Company_with_both_roles_appears_once_per_role()
    {
        var game = Load("igdb/game_7346.json")[0] with
        {
            InvolvedCompanies = [new IgdbInvolvedCompany(new IgdbCompany(1, "Indie", null), Developer: true, Publisher: true)],
        };

        _mapper.ToDetails(game)!.Companies.Select(c => c.Role).ShouldBe([CompanyRole.Developer, CompanyRole.Publisher]);
    }

    [Fact]
    public void Details_map_trailers_first_then_other_videos()
    {
        var trailers = Botw().Trailers;

        trailers.Count.ShouldBe(8);
        trailers.Take(4).ShouldAllBe(t => t.Name == "Trailer");
        trailers[0].ShouldBe(TrailerDto.FromYoutube("Trailer", "zw47_q9wbBE"));
        trailers[0].Url.ShouldBe("https://www.youtube.com/watch?v=zw47_q9wbBE");
        trailers[0].ThumbnailUrl.ShouldBe("https://i.ytimg.com/vi/zw47_q9wbBE/hqdefault.jpg");
    }

    [Fact]
    public void Details_map_websites_with_labels_official_first()
    {
        var websites = Botw().Websites;

        websites[0].ShouldBe(new WebsiteDto("Site oficial", "http://www.zelda.com/breath-of-the-wild/"));
        websites.ShouldContain(new WebsiteDto("Wikipedia", "https://en.wikipedia.org/wiki/The_Legend_of_Zelda:_Breath_of_the_Wild"));
        websites.ShouldContain(w => w.Label == "Nintendo");
        websites.Count.ShouldBe(10);
    }

    [Fact]
    public void Unknown_website_type_uses_the_host_as_label()
    {
        var sites = IgdbMapper.Websites([new IgdbWebsite("https://www.example.org/game", 999), new IgdbWebsite("not a url", 1)]);

        sites.ShouldHaveSingleItem().ShouldBe(new WebsiteDto("example.org", "https://www.example.org/game"));
    }

    [Fact]
    public void Details_map_similar_games()
    {
        var similar = Botw().Similar;

        similar.Select(s => s.Id).ShouldBe(["game:119388", "game:1036", "game:11156", "game:2909"]);
        similar[0].PosterUrl!.ShouldStartWith(ImageBase + "t_cover_big/");
    }

    [Fact]
    public void Banner_falls_back_to_screenshot_and_missing_images_are_null()
    {
        var game = new IgdbGame { Id = 1, Name = "X", Screenshots = [new IgdbImage("sc1")] };

        var item = _mapper.ToItem(game)!;

        item.BackdropUrl.ShouldBe($"{ImageBase}t_1080p/sc1.jpg");
        item.PosterUrl.ShouldBeNull();
        item.Rating.ShouldBeNull();
        item.ReleaseYear.ShouldBeNull();
        item.Genres.ShouldBeEmpty();
    }

    [Fact]
    public void Upcoming_game_without_status_has_null_status()
    {
        var future = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds();

        _mapper.ToDetails(new IgdbGame { Id = 1, Name = "Future", FirstReleaseDate = future })!.Status.ShouldBeNull();
    }

    [Fact]
    public void Explicit_game_status_wins()
    {
        _mapper.ToDetails(new IgdbGame { Id = 1, Name = "EA", GameStatus = new IgdbGameStatus("Early Access") })!.Status.ShouldBe("Early Access");
    }

    [Fact]
    public void Summary_falls_back_to_storyline()
    {
        _mapper.ToItem(new IgdbGame { Id = 1, Name = "X", Summary = " ", Storyline = "Story" })!.Overview.ShouldBe("Story");
    }

    [Fact]
    public void Entries_without_name_are_skipped()
    {
        _mapper.ToItems([new IgdbGame { Id = 1 }, new IgdbGame { Id = 2, Name = "Ok" }]).ShouldHaveSingleItem().SourceId.ShouldBe(2);
        _mapper.ToDetails(new IgdbGame { Id = 3 }).ShouldBeNull();
    }

    [Fact]
    public void Search_fixture_maps_every_row()
    {
        var items = _mapper.ToItems(Load("igdb/search_zelda.json"));

        items.Count.ShouldBe(7);
        items[0].Id.ShouldBe("game:1022");
        items[0].Title.ShouldBe("The Legend of Zelda");
        items[0].ReleaseYear.ShouldBe(1986);
    }

    [Theory]
    [InlineData(95.04, 9.5)]
    [InlineData(100.0, 10.0)]
    [InlineData(0.0, null)]
    [InlineData(null, null)]
    public void Rating_is_scaled_to_ten(double? total, double? expected)
    {
        IgdbMapper.Rating(total).ShouldBe(expected);
    }
}
