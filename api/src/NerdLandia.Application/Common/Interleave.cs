namespace NerdLandia.Application.Common;

public static class EnumerableExtensions
{
    /// <summary>Round-robin merge: a1, b1, c1, a2, b2, c2... Shorter sequences simply run out.</summary>
    public static IReadOnlyList<T> Interleave<T>(this IReadOnlyList<IReadOnlyList<T>> sources)
    {
        var result = new List<T>(sources.Sum(s => s.Count));
        var longest = sources.Count == 0 ? 0 : sources.Max(s => s.Count);
        for (var i = 0; i < longest; i++)
        {
            foreach (var source in sources)
            {
                if (i < source.Count)
                {
                    result.Add(source[i]);
                }
            }
        }

        return result;
    }
}
