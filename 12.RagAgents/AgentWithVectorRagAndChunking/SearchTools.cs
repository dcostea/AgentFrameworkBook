using Helpers;
using Microsoft.Extensions.AI;
using System.Numerics.Tensors;

namespace AgentWithVectorRagAndChunking;

internal static class SearchTools
{
  public static async Task<string> SearchChunksAsync(string query, List<TextChunk> chunks,
    IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
    GeneratedEmbeddings<Embedding<float>> chunkEmbeddings, int topK)
  {
    ColorHelper.PrintColoredLine($"TOOL: search_chunks({query}) [top-k: {topK}]", ConsoleColor.Blue);
    var queryVector = await embeddingGenerator.GenerateVectorAsync(query);
    var hits = chunks
      .Select((chunk, i) => new
      {
        Chunk = chunk,
        Similarity = TensorPrimitives.CosineSimilarity(queryVector.Span, chunkEmbeddings[i].Vector.Span)
      })
      .OrderByDescending(hit => hit.Similarity)
      .ThenBy(hit => hit.Chunk.Id, StringComparer.Ordinal)
      .Take(topK)
      .ToArray();

    ColorHelper.PrintColoredLine($"EVIDENCE: {hits.Length} returned (ranked)", ConsoleColor.Cyan);
    foreach (var hit in hits)
    {
      var chunk = hit.Chunk;
      ColorHelper.PrintColoredLine($"""
      [{chunk.Id}] - {hit.Similarity:F3} cosine similarity
      {chunk.Text}
      ---
      """, ConsoleColor.Cyan);
    }

    return string.Join("\n\n", hits.Select(hit => $"[{hit.Chunk.Id}] {hit.Chunk.Text}"));
  }
}