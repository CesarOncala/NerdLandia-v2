using FluentValidation.TestHelper;
using NerdLandia.Application.Catalog;
using NerdLandia.Application.Common;
using NerdLandia.Application.Lists;
using NerdLandia.Application.Users;
using NerdLandia.Domain.Lists;

namespace NerdLandia.UnitTests.Application;

public class ValidatorTests
{
    [Fact]
    public void Register_accepts_a_valid_request()
    {
        new RegisterRequestValidator().TestValidate(new RegisterRequest("César", "cesar@example.com", "senha1234"))
            .ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("curta1", "password")]
    [InlineData("somenteletras", "password")]
    [InlineData("12345678", "password")]
    [InlineData("", "password")]
    public void Register_enforces_password_rules(string password, string field)
    {
        new RegisterRequestValidator().TestValidate(new RegisterRequest("César", "cesar@example.com", password))
            .ShouldHaveValidationErrorFor(field);
    }

    [Theory]
    [InlineData("C")]
    [InlineData(" ")]
    [InlineData(null)]
    public void Register_requires_display_name_between_2_and_60(string? name)
    {
        new RegisterRequestValidator().TestValidate(new RegisterRequest(name, "a@b.com", "senha1234"))
            .ShouldHaveValidationErrorFor("displayName");
    }

    [Fact]
    public void Register_rejects_display_name_longer_than_60()
    {
        new RegisterRequestValidator().TestValidate(new RegisterRequest(new string('n', 61), "a@b.com", "senha1234"))
            .ShouldHaveValidationErrorFor("displayName");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void Register_requires_a_valid_email(string email)
    {
        new RegisterRequestValidator().TestValidate(new RegisterRequest("César", email, "senha1234"))
            .ShouldHaveValidationErrorFor("email");
    }

    [Fact]
    public void Login_requires_email_and_password()
    {
        var result = new LoginRequestValidator().TestValidate(new LoginRequest(null, ""));

        result.ShouldHaveValidationErrorFor("email");
        result.ShouldHaveValidationErrorFor("password");
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("https://cdn.example.com/a.png", true)]
    [InlineData("http://cdn.example.com/a.png", true)]
    [InlineData("ftp://cdn.example.com/a.png", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("/relative.png", false)]
    public void Profile_avatar_must_be_an_absolute_http_url(string? avatar, bool valid)
    {
        var result = new UpdateProfileRequestValidator().TestValidate(new UpdateProfileRequest("César", avatar));

        if (valid)
        {
            result.ShouldNotHaveValidationErrorFor("avatarUrl");
        }
        else
        {
            result.ShouldHaveValidationErrorFor("avatarUrl");
        }
    }

    [Theory]
    [InlineData("A", null, true)]
    [InlineData("", null, false)]
    [InlineData("   ", null, false)]
    [InlineData(null, null, false)]
    public void Save_list_requires_name(string? name, string? description, bool valid)
    {
        new SaveListRequestValidator().TestValidate(new SaveListRequest(name, description)).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void Save_list_limits_name_and_description()
    {
        var result = new SaveListRequestValidator().TestValidate(new SaveListRequest(new string('a', 61), new string('d', 281)));

        result.ShouldHaveValidationErrorFor("name");
        result.ShouldHaveValidationErrorFor("description");
    }

    [Theory]
    [InlineData("movie:155", true)]
    [InlineData("game:1", true)]
    [InlineData("movie", false)]
    [InlineData(null, false)]
    [InlineData("anime:1", false)]
    public void Add_item_requires_a_valid_catalog_id(string? catalogId, bool valid)
    {
        new AddListItemRequestValidator().TestValidate(new AddListItemRequest(catalogId, null)).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void Add_item_rejects_undefined_status()
    {
        new AddListItemRequestValidator().TestValidate(new AddListItemRequest("movie:1", (ListItemStatus)99))
            .ShouldHaveValidationErrorFor("status");
    }

    [Fact]
    public void Patch_accepts_absent_fields_and_explicit_nulls()
    {
        var validator = new PatchListItemRequestValidator();

        validator.TestValidate(new PatchListItemRequest()).ShouldNotHaveAnyValidationErrors();
        validator.TestValidate(new PatchListItemRequest
        {
            Rating = new Optional<int?>(null),
            Review = new Optional<string?>(null),
            Progress = new Optional<int?>(null),
        }).ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Patch_validates_present_fields()
    {
        var result = new PatchListItemRequestValidator().TestValidate(new PatchListItemRequest
        {
            Status = new Optional<ListItemStatus?>(null),
            Rating = new Optional<int?>(6),
            Review = new Optional<string?>(new string('r', 2001)),
            Progress = new Optional<int?>(-1),
        });

        result.ShouldHaveValidationErrorFor("status");
        result.ShouldHaveValidationErrorFor("rating");
        result.ShouldHaveValidationErrorFor("review");
        result.ShouldHaveValidationErrorFor("progress");
    }

    [Theory]
    [InlineData("ba", "all", 1, true)]
    [InlineData("batman", null, null, true)]
    [InlineData("b", "all", 1, false)]
    [InlineData("  b  ", "all", 1, false)]
    [InlineData("batman", "anime", 1, false)]
    [InlineData("batman", "game", 0, false)]
    [InlineData("batman", "game", 501, false)]
    public void Search_query_rules(string q, string? type, int? page, bool valid)
    {
        new SearchCatalogQueryValidator().TestValidate(new SearchCatalogQuery(q, type, page)).IsValid.ShouldBe(valid);
    }

    [Fact]
    public void Search_query_longer_than_100_characters_is_rejected()
    {
        new SearchCatalogQueryValidator().TestValidate(new SearchCatalogQuery(new string('q', 101), null, null))
            .ShouldHaveValidationErrorFor("q");
    }
}
