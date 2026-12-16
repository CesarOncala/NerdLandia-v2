using System.Text.Json;
using System.Text.Json.Serialization;
using NerdLandia.Application.Common;
using NerdLandia.Application.Lists;
using NerdLandia.Domain.Lists;

namespace NerdLandia.UnitTests.Application;

public class OptionalTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    [Fact]
    public void Absent_fields_have_no_value()
    {
        var patch = JsonSerializer.Deserialize<PatchListItemRequest>("""{"rating":4}""", Web)!;

        patch.Rating.HasValue.ShouldBeTrue();
        patch.Rating.Value.ShouldBe(4);
        patch.Status.HasValue.ShouldBeFalse();
        patch.Review.HasValue.ShouldBeFalse();
        patch.Progress.HasValue.ShouldBeFalse();
    }

    [Fact]
    public void Explicit_null_is_a_value()
    {
        var patch = JsonSerializer.Deserialize<PatchListItemRequest>("""{"review":null,"progress":null}""", Web)!;

        patch.Review.HasValue.ShouldBeTrue();
        patch.Review.Value.ShouldBeNull();
        patch.Progress.HasValue.ShouldBeTrue();
        patch.Progress.Value.ShouldBeNull();
    }

    [Fact]
    public void Enums_are_read_as_camel_case_strings()
    {
        var patch = JsonSerializer.Deserialize<PatchListItemRequest>("""{"status":"inProgress"}""", Web)!;

        patch.Status.Value.ShouldBe(ListItemStatus.InProgress);
    }

    [Fact]
    public void Absent_value_throws_on_access_and_serializes_as_null()
    {
        var absent = Optional<int>.Absent;

        Should.Throw<InvalidOperationException>(() => absent.Value);
        absent.ToString().ShouldBe("<absent>");
        JsonSerializer.Serialize(absent).ShouldBe("null");
        JsonSerializer.Serialize(new Optional<int>(3)).ShouldBe("3");
    }
}
