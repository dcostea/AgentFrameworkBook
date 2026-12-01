using System.Text.RegularExpressions;

namespace RagShared;

public static class FullTextQuery
{
    public static string FromText(string text) =>
        string.Join(" OR ", Regex.Matches(text, @"[\p{L}\p{N}]+")
            .Select(match => match.Value.ToLowerInvariant())
            .Distinct(StringComparer.Ordinal)
            .Select(term => $"\"{term}\""));
}
