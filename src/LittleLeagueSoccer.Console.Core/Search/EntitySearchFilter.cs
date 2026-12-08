using System.Globalization;
using System.Text;

namespace LittleLeagueSoccer.Console.Core.Search;

public static class EntitySearchFilter
{
    public static IReadOnlyList<T> Apply<T>(IEnumerable<T> items, string? query, Func<T, string> searchableText)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(searchableText);

        var terms = Normalize(query)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (terms.Length == 0)
        {
            return items.ToArray();
        }

        return items
            .Where(item =>
            {
                var text = Normalize(searchableText(item));
                return terms.All(term => text.Contains(term, StringComparison.Ordinal));
            })
            .ToArray();
    }

    private static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }
}
