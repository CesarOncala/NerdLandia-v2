using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace NerdLandia.Domain.Catalog;

/// <summary>
/// Stable identifier of a catalog entry in the form <c>&lt;type&gt;:&lt;sourceId&gt;</c>,
/// e.g. <c>movie:155</c>, <c>tv:1399</c>, <c>game:1020</c>.
/// </summary>
public readonly record struct CatalogId
{
    public const int MaxLength = 32;

    public CatalogId(MediaType type, long sourceId)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown media type.");
        }

        if (sourceId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceId), sourceId, "Source id must be positive.");
        }

        Type = type;
        SourceId = sourceId;
    }

    public MediaType Type { get; }

    public long SourceId { get; }

    public MediaSource Source => Type.SourceOf();

    public static CatalogId Parse(string value) =>
        TryParse(value, out var id)
            ? id
            : throw new FormatException($"'{value}' is not a valid catalog id. Expected '<movie|tv|game>:<positive number>'.");

    public static bool TryParse([NotNullWhen(true)] string? value, out CatalogId id)
    {
        id = default;
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
        {
            return false;
        }

        var separator = value.IndexOf(':', StringComparison.Ordinal);
        if (separator <= 0 || separator == value.Length - 1)
        {
            return false;
        }

        if (!MediaTypes.TryParse(value[..separator], out var type))
        {
            return false;
        }

        var number = value.AsSpan(separator + 1);
        if (!long.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var sourceId) || sourceId <= 0)
        {
            return false;
        }

        id = new CatalogId(type, sourceId);
        return true;
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Type.ToContractValue()}:{SourceId}");
}
