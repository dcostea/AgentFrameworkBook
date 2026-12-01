using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using ModelContextProtocol.Client;
using OpenAI;
using RagShared;
using System.Net.Http.Headers;
using System.Text;

Console.WriteLine("Try: What depends on the service responsible for wheel calibration?");
IConfigurationRoot configuration = new ConfigurationBuilder()
  .AddUserSecrets<Program>()
  .Build();
using HttpClient neo4j = new()
{
  BaseAddress = new Uri(Environment.GetEnvironmentVariable("RAG_NEO4J_URI") ??
      configuration["Neo4j:Uri"] ?? "http://localhost:17474/")
};
string username = configuration["Neo4j:Username"] ?? "neo4j";
string password = Environment.GetEnvironmentVariable("NEO4J_PASSWORD") ??
    configuration["Neo4j:Password"] ??
    throw new InvalidOperationException("Set the Neo4j:Password user secret or NEO4J_PASSWORD.");
neo4j.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
    Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));

Console.WriteLine("Ingesting documents and dependencies into Neo4j...");
using var ingestionTimeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
await GraphIngestion.IndexAsync(neo4j, SampleData.Documents, SampleData.Dependencies, ingestionTimeout.Token);
Console.WriteLine($"Neo4j corpus ready: {SampleData.Documents.Count} documents and {SampleData.Dependencies.Count} dependencies upserted.");

await using McpClient toolbox = await McpSearch.ConnectAsync();
Console.WriteLine("\n6. Graph-enriched RAG — full-text seed, then incoming dependencies over MCP");
Console.WriteLine("One matching document seeds a fixed two-hop traversal; no service selection is needed.");
Console.WriteLine("Enter a question; an empty line exits.");

using IChatClient chatClient = new OpenAIClient(configuration["OpenAI:ApiKey"])
  .GetChatClient(configuration["OpenAI:ModelId"])
  .AsIChatClient();
using CancellationTokenSource cancellation = new();

void Cancel(object? _, ConsoleCancelEventArgs eventArgs)
{
  eventArgs.Cancel = true;
  cancellation.Cancel();
}

Console.CancelKeyPress += Cancel;

try
{
  while (!cancellation.IsCancellationRequested)
  {
    Console.Write("\nQuestion: ");
    string? question = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(question))
    {
      break;
    }

    Console.WriteLine($"Full-text query: {FullTextQuery.FromText(question)}");
    IReadOnlyList<SearchHit> hits = await McpSearch.GraphEnrichedAsync(
        toolbox,
        question,
        top: 3,
        cancellation.Token);

    Console.WriteLine($"\nSelected context ({hits.Count} hits)");
    int rank = 0;
    foreach (SearchHit hit in hits)
    {
      Console.WriteLine($"  {++rank}. [{hit.Id}] {hit.Title} | {hit.Source} | score={hit.Score:F4}");
      Console.WriteLine($"    {hit.Text}");
      Console.WriteLine($"    {hit.Evidence}");
    }

    if (hits.Count == 0)
    {
      Console.WriteLine("No supporting documents were retrieved; no model call was made.");
    }
    else
    {
      string answer = await RagAnswer.GenerateAsync(
          chatClient,
          question,
          hits,
          cancellation.Token);

      Console.WriteLine($"\nASSISTANT: {answer}");
    }
  }
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
  Console.WriteLine("\nCancelled.");
}
finally
{
  Console.CancelKeyPress -= Cancel;
}
