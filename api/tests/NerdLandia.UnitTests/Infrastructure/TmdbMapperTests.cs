using System.Text.Json;
using NerdLandia.Application.Catalog;
using NerdLandia.Domain.Catalog;
using NerdLandia.Infrastructure.Catalog.Tmdb;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class TmdbMapperTests
{
    private const string ImageBase = "https://image.tmdb.org/t/p/";
    private readonly TmdbMapper _mapper = new(ImageBase);

    private static T Load<T>(string fixture) => JsonSerializer.Deserialize<T>(Fixtures.Read(fixture), TmdbClient.Json)!;

    private static Dictionary<int, string> Genres(string fixture) =>
        Load<TmdbGenreList>(fixture).Genres!.ToDictionary(g => g.Id, g => g.Name);

    [Fact]
    public void Movie_details_map_core_fields_in_portuguese()
    {
        var details = _mapper.ToDetails(Load<TmdbDetails>("tmdb/movie_155.json"), MediaType.Movie, Genres("tmdb/genre_movie.json"));

        details.Id.ShouldBe("movie:155");
        details.Source.ShouldBe(MediaSource.Tmdb);
        details.Title.ShouldBe("Batman: O Cavaleiro das Trevas");
        details.Overview!.ShouldStartWith("Após dois anos");
        details.OverviewLanguage.ShouldBe("pt");
        details.Tagline.ShouldBe("Bem-vindo ao mundo sem regras.");
        details.ReleaseDate.ShouldBe("2008-07-16");
        details.ReleaseYear.ShouldBe(2008);
        details.RuntimeMinutes.ShouldBe(152);
        details.Seasons.ShouldBeNull();
        details.Episodes.ShouldBeNull();
        details.Status.ShouldBe("Released");
        details.Rating.ShouldBe(8.5);
        details.Genres.ShouldBe(["Ação", "Thriller", "Crime"]);
        details.Platforms.ShouldBeEmpty();
    }

    [Fact]
    public void Movie_details_map_images_with_contract_sizes()
    {
        var details = _mapper.ToDetails(Load<TmdbDetails>("tmdb/movie_155.json"), MediaType.Movie, Genres("tmdb/genre_movie.json"));

        details.PosterUrl.ShouldBe($"{ImageBase}w500/dutnVGV9ljCZh84bkTE1TVZ4s4Y.jpg");
        details.BackdropUrl.ShouldBe($"{ImageBase}w1280/cfT29Im5VDvjE0RpyKOSdCKZal7.jpg");
        details.Images.Backdrops.Count.ShouldBe(12);
        details.Images.Backdrops[0].ShouldBe($"{ImageBase}w1280/cfT29Im5VDvjE0RpyKOSdCKZal7.jpg");
        details.Images.Backdrops.ShouldAllBe(u => u.StartsWith(ImageBase + "w1280/"));
        details.Images.Posters.Count.ShouldBe(12);
        details.Images.Posters.ShouldAllBe(u => u.StartsWith(ImageBase + "w500/"));
        details.Images.Screenshots.ShouldBeEmpty();
    }

    [Fact]
    public void Movie_details_map_production_companies_with_logos()
    {
        var details = _mapper.ToDetails(Load<TmdbDetails>("tmdb/movie_155.json"), MediaType.Movie, Genres("tmdb/genre_movie.json"));

        details.Companies.Select(c => c.Name).ShouldBe(["Warner Bros. Pictures", "Legendary Pictures", "Syncopy", "DC"]);
        details.Companies.ShouldAllBe(c => c.Role == CompanyRole.Production);
        details.Companies[0].LogoUrl.ShouldBe($"{ImageBase}w185/zhD3hhtKB5qyv7ZeL4uLpNxgMVU.png");
    }

    [Fact]
    public void Movie_trailers_are_youtube_only_portuguese_first()
    {
        var details = _mapper.ToDetails(Load<TmdbDetails>("tmdb/movie_155.json"), MediaType.Movie, Genres("tmdb/genre_movie.json"));

        details.Trailers.ShouldNotBeEmpty();
        details.Trailers[0].Name.ShouldContain("Legendado");
        details.Trailers.ShouldAllBe(t => t.Url == $"https://www.youtube.com/watch?v={t.YoutubeKey}");
        details.Trailers.ShouldAllBe(t => t.ThumbnailUrl == $"https://i.ytimg.com/vi/{t.YoutubeKey}/hqdefault.jpg");
        details.Trailers.ShouldNotContain(t => t.YoutubeKey == "123456");
        details.Trailers.ShouldNotContain(t => t.Name.Contains("Clip"));
    }

    [Fact]
    public void Movie_websites_and_similar_items()
    {
        var details = _mapper.ToDetails(Load<TmdbDetails>("tmdb/movie_155.json"), MediaType.Movie, Genres("tmdb/genre_movie.json"));

        details.Websites.ShouldContain(new WebsiteDto("IMDb", "https://www.imdb.com/title/tt0468569/"));
        details.Websites.ShouldContain(new WebsiteDto("TMDb", "https://www.themoviedb.org/movie/155"));
        details.Websites.ShouldNotContain(w => w.Label == "Site oficial");

        details.Similar.Count.ShouldBe(4);
        details.Similar[0].Id.ShouldBe("movie:268");
        details.Similar[0].Genres.ShouldBe(["Fantasia", "Ação", "Crime"]);
        details.Similar.ShouldAllBe(s => s.Type == MediaType.Movie);
    }

    [Fact]
    public void Tv_details_map_seasons_episodes_runtime_and_companies()
    {
        var details = _mapper.ToDetails(Load<TmdbDetails>("tmdb/tv_1399.json"), MediaType.Tv, Genres("tmdb/genre_tv.json"));

        details.Id.ShouldBe("tv:1399");
        details.Title.ShouldBe("Game of Thrones");
        details.ReleaseDate.ShouldBe("2011-04-17");
        details.Seasons.ShouldBe(8);
        details.Episodes.ShouldBe(73);
        details.RuntimeMinutes.ShouldBe(80); // episode_run_time is empty: falls back to the last episode
        details.Status.ShouldBe("Ended");
        details.Companies.ShouldContain(c => c.Name == "HBO" && c.LogoUrl == $"{ImageBase}w185/tuomPhY2UtuPTqqFnKMVHvSb724.png");
        details.Companies.ShouldContain(c => c.Name == "Television 360" && c.LogoUrl == null);
        details.Websites[0].ShouldBe(new WebsiteDto("Site oficial", "https://www.hbo.com/game-of-thrones"));
        details.Websites.ShouldContain(new WebsiteDto("IMDb", "https://www.imdb.com/title/tt0944947/"));
        details.Trailers.ShouldNotBeEmpty();
        details.Trailers.ShouldNotContain(t => t.Name == "Opening Credits");
        details.Similar[0].Id.ShouldBe("tv:94997");
    }

    [Fact]
    public void Empty_portuguese_overview_falls_back_to_english()
    {
        var details = Load<TmdbDetails>("tmdb/movie_155.json") with { Overview = "", Tagline = null };
        var english = Load<TmdbDetails>("tmdb/movie_155_en.json");

        var mapped = _mapper.ToDetails(details, MediaType.Movie, Genres("tmdb/genre_movie.json"), english);

        mapped.Overview!.ShouldStartWith("Batman raises the stakes");
        mapped.OverviewLanguage.ShouldBe("en");
        mapped.Tagline.ShouldBe("Welcome to a world without rules.");
        mapped.Title.ShouldBe("Batman: O Cavaleiro das Trevas");
    }

    [Fact]
    public void Tv_runtime_prefers_average_episode_runtime()
    {
        var details = Load<TmdbDetails>("tmdb/tv_1399.json") with { EpisodeRunTime = [50, 61] };

        _mapper.ToDetails(details, MediaType.Tv, new Dictionary<int, string>()).RuntimeMinutes.ShouldBe(56);
    }

    [Fact]
    public void Companies_fall_back_to_networks_when_there_are_no_production_companies()
    {
        var details = Load<TmdbDetails>("tmdb/tv_1399.json") with { ProductionCompanies = [] };

        _mapper.ToDetails(details, MediaType.Tv, new Dictionary<int, string>()).Companies
            .ShouldHaveSingleItem().Name.ShouldBe("HBO");
    }

    [Fact]
    public void Trending_rows_map_genres_from_the_genre_list()
    {
        var page = Load<TmdbPage<TmdbListResult>>("tmdb/trending_movie.json");

        var items = _mapper.ToItems(page.Results, MediaType.Movie, Genres("tmdb/genre_movie.json"));

        items.Count.ShouldBe(6);
        items[0].Id.ShouldBe("movie:1003596");
        items[0].Genres.ShouldBe(["Ficção científica", "Ação", "Aventura"]);
        items[0].PosterUrl!.ShouldStartWith(ImageBase + "w500/");
        items[0].BackdropUrl!.ShouldStartWith(ImageBase + "w1280/");
    }

    [Fact]
    public void Multi_search_skips_people_and_uses_media_type()
    {
        var page = Load<TmdbPage<TmdbListResult>>("tmdb/search_multi_batman.json");

        var items = _mapper.ToItems(page.Results, null, new Dictionary<int, string>());

        items.Count.ShouldBe(6);
        items.ShouldNotContain(i => i.SourceId == 3894);
        items.ShouldContain(i => i.Id == "movie:414906");
        items.ShouldContain(i => i.Id == "tv:2287");
    }

    [Theory]
    [InlineData("2008-07-16", 2008)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("abcd", null)]
    public void Year_parsing(string? date, int? expected)
    {
        TmdbMapper.Year(date).ShouldBe(expected);
    }

    [Theory]
    [InlineData(8.542, 100, 8.5)]
    [InlineData(8.55, 100, 8.6)]
    [InlineData(0.0, 0, null)]
    [InlineData(7.0, 0, null)]
    [InlineData(null, 10, null)]
    public void Rating_rounding(double? average, int count, double? expected)
    {
        TmdbMapper.Rating(average, count).ShouldBe(expected);
    }

    [Fact]
    public void Image_returns_null_for_missing_path()
    {
        _mapper.Image(null, "w500").ShouldBeNull();
        _mapper.Image("", "w500").ShouldBeNull();
        _mapper.Image("x.jpg", "w500").ShouldBe(ImageBase + "w500/x.jpg");
    }
}
