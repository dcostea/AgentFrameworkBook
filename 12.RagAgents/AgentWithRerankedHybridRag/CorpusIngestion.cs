using Microsoft.Extensions.AI;
using System.Text.Json;

namespace AgentWithRerankedHybridRag;

internal static class CorpusIngestion
{
  public static async Task<Document[]> LoadDocumentsAsync()
  {
    var json = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "data", "corpus.json"));
    return JsonSerializer.Deserialize<Document[]>(json)!;
  }

  public static async Task<GeneratedEmbeddings<Embedding<float>>> EmbedDocumentsAsync(
    Document[] documents, IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator)
  {
    var embeddings = await embeddingGenerator.GenerateAsync(documents.Select(doc => $"{doc.Title}\n{doc.Text}"));
    if (embeddings.Count != documents.Length)
      throw new InvalidOperationException("Expected one embedding per document.");

    return embeddings;
  }
}