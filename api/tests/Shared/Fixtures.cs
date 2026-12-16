namespace NerdLandia.Tests.Shared;

/// <summary>Recorded TMDb/IGDB responses (trimmed real payloads) under <c>tests/Fixtures</c>.</summary>
public static class Fixtures
{
    public static string Read(string relativePath) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", relativePath.Replace('/', Path.DirectorySeparatorChar)));
}
