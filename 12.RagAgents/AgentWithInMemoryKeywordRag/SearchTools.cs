using Helpers;
using System.Text.RegularExpressions;

namespace AgentWithInMemoryKeywordRag;

internal static class SearchTools
{
  public static string SearchKeywords(string[] keywords, Document[] documents, int topK)
  {
    ColorHelper.PrintColoredLine($"TOOL: search_keywords({string.Join(", ", keywords)}) [top-k: {topK}]", ConsoleColor.Blue);
    var hits = documents
      .Select(doc => new
      {
        Document = doc,
        Matches = Regex.Matches($"{doc.Title}\n{doc.Text}".Replace('_', ' '), @"\w+")
          .Count(word => keywords.Contains(word.Value, StringComparer.OrdinalIgnoreCase))
      })
      .Where(hit => hit.Matches > 0)
      .OrderByDescending(hit => hit.Matches)
      .ThenBy(hit => hit.Document.Id, StringComparer.Ordinal)
      .Take(topK)
      .ToArray();

    if (hits.Length == 0)
    {
      ColorHelper.PrintColoredLine("EVIDENCE: No matching documents.", ConsoleColor.Cyan);
      return "No matching documents.";
    }

    ColorHelper.PrintColoredLine($"EVIDENCE: {hits.Length} returned (ranked)", ConsoleColor.Cyan);
    foreach (var hit in hits)
    {
      var doc = hit.Document;
      ColorHelper.PrintColoredLine($"""
      [{doc.Id}] {doc.Title} ({doc.Component}) - {hit.Matches} keyword matches
      {doc.Text}
      ---
      """, ConsoleColor.Cyan);
    }

    return string.Join("\n\n", hits.Select(hit => hit.Document)
      .Select(doc => string.Join('\n', $"""
        [{doc.Id}] {doc.Title} ({doc.Component})
        """,
        doc.Text)));
  }
}