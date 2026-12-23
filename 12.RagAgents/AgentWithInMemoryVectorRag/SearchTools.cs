using Helpers;
using Microsoft.Extensions.AI;
using System.Numerics.Tensors;

namespace AgentWithInMemoryVectorRag;

internal static class SearchTools
{
  public static async Task<string> SearchDocumentsAsync(string query, Document[] documents,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    GeneratedEmbeddings<Embedding<float>> documentEmbeddings, int topK)
  {
    ColorHelper.PrintColoredLine($"TOOL: search_documents({query}) [top-k: {topK}]", ConsoleColor.Blue);
    var queryVector = await embeddingGenerator.GenerateVectorAsync(query);
    var hits = documents
      .Select((doc, i) => new
      {
        Document = doc,
        Similarity = TensorPrimitives.CosineSimilarity(queryVector.Span, documentEmbeddings[i].Vector.Span)
      })
      .OrderByDescending(hit => hit.Similarity)
      .ThenBy(hit => hit.Document.Id, StringComparer.Ordinal)
      .Take(topK)
      .ToArray();

    ColorHelper.PrintColoredLine($"EVIDENCE: {hits.Length} returned (ranked)", ConsoleColor.Cyan);
    var evidence = new List<string>();
    foreach (var hit in hits)
    {
      var doc = hit.Document;
      var heading = $"[{doc.Id}] {doc.Title} ({doc.Component})";
      ColorHelper.PrintColoredLine($"""
      {heading} - {hit.Similarity:F3} cosine similarity
      {doc.Text}
      ---
      """, ConsoleColor.Cyan);
      evidence.Add(string.Join('\n', heading, doc.Text));
    }

    return string.Join("\n\n", evidence);
  }
}