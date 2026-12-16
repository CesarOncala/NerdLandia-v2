using Npgsql;
using NerdLandia.Infrastructure.Persistence;

namespace NerdLandia.UnitTests.Infrastructure;

public class PostgresConnectionStringTests
{
    [Fact]
    public void Keyword_strings_pass_through_unchanged()
    {
        const string value = "Host=localhost;Port=5432;Database=nerdlandia;Username=app;Password=secret";

        PostgresConnectionString.Normalize($"  {value} ").ShouldBe(value);
    }

    [Fact]
    public void Neon_style_urls_become_npgsql_keyword_strings()
    {
        var normalized = PostgresConnectionString.Normalize(
            "postgresql://app_owner:p%40ss%3Aword@ep-cool-name-123456.sa-east-1.aws.neon.tech/nerdlandia?sslmode=require&channel_binding=require");

        var builder = new NpgsqlConnectionStringBuilder(normalized);
        builder.Host.ShouldBe("ep-cool-name-123456.sa-east-1.aws.neon.tech");
        builder.Port.ShouldBe(5432);
        builder.Database.ShouldBe("nerdlandia");
        builder.Username.ShouldBe("app_owner");
        builder.Password.ShouldBe("p@ss:word");
        builder.SslMode.ShouldBe(SslMode.Require);
        builder.ChannelBinding.ShouldBe(ChannelBinding.Require);
    }

    [Fact]
    public void Postgres_scheme_with_explicit_port_and_verify_full()
    {
        var builder = new NpgsqlConnectionStringBuilder(
            PostgresConnectionString.Normalize("postgres://user:pw@db.example.com:6543/app?sslmode=verify-full&application_name=x"));

        builder.Port.ShouldBe(6543);
        builder.SslMode.ShouldBe(SslMode.VerifyFull);
        builder.Username.ShouldBe("user");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_values_are_rejected(string value) =>
        Should.Throw<ArgumentException>(() => PostgresConnectionString.Normalize(value));
}
