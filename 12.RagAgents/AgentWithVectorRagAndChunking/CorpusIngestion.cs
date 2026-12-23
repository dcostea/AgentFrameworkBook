using Helpers;
using Microsoft.Extensions.AI;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentWithVectorRagAndChunking;

internal enum ChunkingStrategy
{
  Paragraph,
  Sentence
}

internal static class CorpusIngestion
{
  public static async Task<Document[]> LoadDocumentsAsync()
  {
    var json = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "data", "corpus.json"));
    return JsonSerializer.Deserialize<Document[]>(json)!;
  }

  public static List<TextChunk> SplitIntoChunks(Document[] documents, ChunkingStrategy strategy)
  {
    List<TextChunk> chunks = [];
    foreach (var document in documents)
    {
      ColorHelper.PrintColoredLine($"SOURCE [{document.Id}] {document.Title}", ConsoleColor.Gray);
      var parts = strategy switch
      {
        ChunkingStrategy.Paragraph => Regex.Split(document.Text.ReplaceLineEndings("\n"), @"\n\s*\n"),
        ChunkingStrategy.Sentence => document.Text.Split('.'),
        _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, null)
      };

      var number = 0;
      foreach (var part in parts)
      {
        var text = part.Trim();
        if (text.Length == 0) continue;
        var chunk = new TextChunk { Id = $"{document.Id}#{++number}", Text = text };
        ColorHelper.PrintColoredLine($"[{chunk.Id}] {chunk.Text}", ConsoleColor.Gray);
        chunks.Add(chunk);
      }

      ColorHelper.PrintColoredLine("---", ConsoleColor.Gray);
    }

    return chunks;
  }

  public static async Task<GeneratedEmbeddings<Embedding<float>>> EmbedChunksAsync(
    List<TextChunk> chunks, IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator)
  {
    // Embedding i belongs to chunk i.
    var embeddings = await embeddingGenerator.GenerateAsync(chunks.Select(chunk => chunk.Text));
    if (embeddings.Count != chunks.Count)
      throw new InvalidOperationException("Expected one embedding per chunk.");

    return embeddings;
  }
}