using Helpers;
using Microsoft.Extensions.AI;
using System.Numerics.Tensors;
using System.Text.RegularExpressions;

namespace AgentWithRerankedHybridRag;

internal static class SearchTools
{
  public static async Task<string> SearchHybridAsync(string[] keywords, string question, Document[] documents,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    GeneratedEmbeddings<Embedding<float>> documentEmbeddings,
    IChatClient chatClient, int topK)
  {
    ColorHelper.PrintColoredLine($"TOOL: search_hybrid({string.Join(", ", keywords)}) [top-k: {topK}]", ConsoleColor.Blue);

    // 1. Rank the documents twice: once by matching words and once by meaning.
    var keywordHits = documents
      .Select(doc => (Doc: doc, Matches: Regex.Matches($"{doc.Title}\n{doc.Text}".Replace('_', ' '), @"\w+")
        .Count(word => keywords.Contains(word.Value, StringComparer.OrdinalIgnoreCase))))
      .Where(hit => hit.Matches > 0)
      .OrderByDescending(hit => hit.Matches).ThenBy(hit => hit.Doc.Id, StringComparer.Ordinal)
      .Take(4).ToArray();

    var queryVector = await embeddingGenerator.GenerateVectorAsync(question);
    var vectorHits = documents
      .Select((doc, i) => (Doc: doc,
        Similarity: TensorPrimitives.CosineSimilarity(queryVector.Span, documentEmbeddings[i].Vector.Span)))
      .OrderByDescending(hit => hit.Similarity).ThenBy(hit => hit.Doc.Id, StringComparer.Ordinal)
      .Take(4).ToArray();

    ColorHelper.PrintColoredLine($"KEYWORD (matches): {string.Join(", ", keywordHits.Select(x => $"{x.Doc.Id}: {x.Matches}"))}", ConsoleColor.Gray);
    ColorHelper.PrintColoredLine($"VECTOR (cosine): {string.Join(", ", vectorHits.Select(x => $"{x.Doc.Id}: {x.Similarity:F3}"))}", ConsoleColor.Gray);

    // 2. Fuse positions, not raw scores. Keep up to six candidates for reranking.
    var fusedCandidates = HybridRanking.ReciprocalRankFusion(keywordHits.Select(x => x.Doc), vectorHits.Select(x => x.Doc))
      .Take(6).ToArray();
    ColorHelper.PrintColoredLine($"RRF: {string.Join(", ", fusedCandidates.Select(x => $"{x.Document.Id}: {x.Score:F4}"))}", ConsoleColor.Gray);

    // 3. Rerank against the original question before applying the final result limit.
    var rerankedDocuments = await HybridRanking.RerankAsync(chatClient, question, fusedCandidates.Select(x => x.Document).ToArray());
    ColorHelper.PrintColoredLine($"FINAL ORDER: {string.Join(" -> ", rerankedDocuments.Select(doc => doc.Id))}", ConsoleColor.Gray);
    var hits = rerankedDocuments.Take(topK).ToArray();
    ColorHelper.PrintColoredLine($"EVIDENCE: {hits.Length} returned (ranked)", ConsoleColor.Cyan);
    var evidence = new List<string>();
    foreach (var doc in hits)
    {
      var heading = $"[{doc.Id}] {doc.Title} ({doc.Component})";
      ColorHelper.PrintColoredLine($"""
      {heading}
      {doc.Text}
      ---
      """, ConsoleColor.Cyan);
      evidence.Add(string.Join('\n', heading, doc.Text));
    }

    return string.Join("\n\n", evidence);
  }
}