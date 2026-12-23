using System.Text.Json;

namespace AgentWithInMemoryKeywordRag;

internal static class CorpusIngestion
{
  public static async Task<Document[]> LoadDocumentsAsync()
  {
    var json = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "data", "corpus.json"));

    return JsonSerializer.Deserialize<Document[]>(json)!;
  }
}