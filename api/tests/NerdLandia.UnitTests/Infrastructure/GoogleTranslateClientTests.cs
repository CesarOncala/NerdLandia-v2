using System.Net;
using System.Text.Json;
using NerdLandia.Infrastructure.Translation;
using NerdLandia.Tests.Shared;

namespace NerdLandia.UnitTests.Infrastructure;

public class GoogleTranslateClientTests
{
    private static GoogleTranslateClient Create(FakeHttpHandler http) =>
        new(new HttpClient(http) { BaseAddress = new Uri(GoogleTranslateClient.BaseUrl) }, new TranslationThrottle());

    [Fact]
    public void Parses_a_recorded_response_concatenating_segments()
    {
        var result = GoogleTranslateClient.Parse(Fixtures.Read("translate/gtx_en_pt.json"));

        result.Text.ShouldBe("The Legend of Zelda: Breath of the Wild é o primeiro jogo 3D de mundo aberto da série Zelda. Link pode viajar para qualquer lugar.");
        result.DetectedLanguage.ShouldBe("en");
    }

    [Theory]
    [InlineData("""{"error":"x"}""")]
    [InlineData("[]")]
    [InlineData("[null]")]
    [InlineData("[[]]")]
    [InlineData("<html>blocked</html>")]
    public void Malformed_payloads_throw(string json)
    {
        Should.Throw<JsonException>(() => GoogleTranslateClient.Parse(json));
    }

    [Fact]
    public async Task Posts_the_text_to_the_gtx_endpoint()
    {
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json(Fixtures.Read("translate/gtx_en_pt.json")));

        var result = await Create(http).TranslateAsync("Link can travel anywhere & more.", "pt", CancellationToken.None);

        result.DetectedLanguage.ShouldBe("en");
        var request = http.Requests.Single();
        request.Method.ShouldBe(HttpMethod.Post);
        request.Uri.AbsoluteUri.ShouldBe("https://translate.googleapis.com/translate_a/single?client=gtx&sl=auto&tl=pt&dt=t");
        request.Body.ShouldBe("q=Link+can+travel+anywhere+%26+more.");
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task Http_errors_throw(HttpStatusCode status)
    {
        var http = new FakeHttpHandler().On(_ => true, _ => FakeHttpHandler.Json("{}", status));

        await Should.ThrowAsync<HttpRequestException>(() => Create(http).TranslateAsync("text", "pt", CancellationToken.None));
    }

    [Fact]
    public async Task Long_texts_are_split_and_translated_in_order()
    {
        var http = new FakeHttpHandler().On(_ => true, r =>
        {
            var q = Uri.UnescapeDataString(r.Body["q=".Length..].Replace('+', ' '));
            return FakeHttpHandler.Json(JsonSerializer.Serialize(new object?[] { new[] { new object?[] { q.ToUpperInvariant(), q } }, null, "en" }));
        });
        var sentence = new string('a', 99) + ". ";
        var text = string.Concat(Enumerable.Repeat(sentence, 100)); // 10,100 chars

        var result = await Create(http).TranslateAsync(text, "pt", CancellationToken.None);

        http.Requests.Count.ShouldBe(3);
        http.Requests.ShouldAllBe(r => r.Body.Length < GoogleTranslateClient.MaxChunkLength + 10);
        result.Text.ShouldBe(text.ToUpperInvariant());
    }

    [Fact]
    public void Split_prefers_paragraph_then_sentence_then_word_boundaries()
    {
        GoogleTranslateClient.Split("short", 10).ShouldBe(["short"]);
        GoogleTranslateClient.Split("aaaa bbbb. cccc dddd", 12).ShouldBe(["aaaa bbbb. ", "cccc dddd"]);
        GoogleTranslateClient.Split("aaaaaaa\nbbbbbbbb", 10).ShouldBe(["aaaaaaa\n", "bbbbbbbb"]);
        GoogleTranslateClient.Split(new string('x', 25), 10).ShouldBe([new string('x', 10), new string('x', 10), new string('x', 5)]);
        string.Concat(GoogleTranslateClient.Split(new string('y', 9999), 4500)).Length.ShouldBe(9999);
    }
}
