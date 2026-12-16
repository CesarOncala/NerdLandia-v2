namespace NerdLandia.Application.Catalog;

/// <summary>
/// Portuguese names for IGDB's fixed genre list. IGDB has only about two dozen genres and no
/// localization, so a table is deterministic and free, unlike machine translation (which also
/// rendered "Shooter" as "Atirador"). Unknown genres keep their name and fall back to the translator.
/// </summary>
public static class GameGenres
{
    private static readonly Dictionary<string, string> Portuguese = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Adventure"] = "Aventura",
        ["Arcade"] = "Arcade",
        ["Card & Board Game"] = "Cartas e tabuleiro",
        ["Fighting"] = "Luta",
        ["Hack and slash/Beat 'em up"] = "Hack and slash",
        ["Indie"] = "Indie",
        ["MOBA"] = "MOBA",
        ["Music"] = "Música",
        ["Pinball"] = "Pinball",
        ["Platform"] = "Plataforma",
        ["Point-and-click"] = "Point-and-click",
        ["Puzzle"] = "Quebra-cabeça",
        ["Quiz/Trivia"] = "Quiz",
        ["Racing"] = "Corrida",
        ["Real Time Strategy (RTS)"] = "Estratégia em tempo real",
        ["Role-playing (RPG)"] = "RPG",
        ["Shooter"] = "Tiro",
        ["Simulator"] = "Simulação",
        ["Sport"] = "Esporte",
        ["Strategy"] = "Estratégia",
        ["Tactical"] = "Tático",
        ["Turn-based strategy (TBS)"] = "Estratégia por turnos",
        ["Visual Novel"] = "Visual novel",
    };

    private static readonly HashSet<string> PortugueseNames = new(Portuguese.Values, StringComparer.OrdinalIgnoreCase);

    /// <summary>The Portuguese name of an IGDB genre, or the original name when the table doesn't know it.</summary>
    public static string Localize(string genre) =>
        Portuguese.TryGetValue(genre.Trim(), out var name) ? name : genre.Trim();

    /// <summary>True when the genre is already one of the table's Portuguese names (no translation needed).</summary>
    public static bool IsLocalized(string genre) => PortugueseNames.Contains(genre.Trim());
}
