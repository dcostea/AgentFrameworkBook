using System.Net.Http.Json;
using System.Text.Json;

namespace RagShared;

public static class GraphIngestion
{
    public static async Task IndexAsync(HttpClient client, IReadOnlyList<Document> documents,
        IReadOnlyList<Dependency> dependencies, CancellationToken cancellationToken = default)
    {
        await ExecuteAsync("""
            CREATE CONSTRAINT rag_sample_service_name_unique IF NOT EXISTS
            FOR (service:RagSampleService) REQUIRE service.name IS UNIQUE
            """);
        await ExecuteAsync("""
            CREATE CONSTRAINT rag_sample_document_id_unique IF NOT EXISTS
            FOR (document:RagSampleDocument) REQUIRE document.id IS UNIQUE
            """);
        await ExecuteAsync("""
            CREATE FULLTEXT INDEX rag_sample_document_text IF NOT EXISTS
            FOR (document:RagSampleDocument) ON EACH [document.title, document.text]
            OPTIONS {indexConfig: {`fulltext.analyzer`: 'english'}}
            """);

        await ExecuteAsync("""
            UNWIND $documents AS item
            MERGE (service:RagSampleService {name: item.Service})
            MERGE (document:RagSampleDocument {id: item.Id})
            SET document.title = item.Title, document.text = item.Text
            MERGE (document)-[:DESCRIBES]->(service)
            """, new { documents });
        await ExecuteAsync("""
            UNWIND $dependencies AS item
            MATCH (source:RagSampleService {name: item.From}),
                  (target:RagSampleService {name: item.To})
            MERGE (source)-[:DEPENDS_ON]->(target)
            """, new { dependencies });
        await ExecuteAsync("CALL db.awaitIndex('rag_sample_document_text', 60)");

        async Task ExecuteAsync(string statement, object? parameters = null)
        {
            using HttpResponseMessage response = await client.PostAsJsonAsync("db/neo4j/tx/commit",
                new { statements = new[] { new { statement, parameters = parameters ?? new { } } } },
                new JsonSerializerOptions { PropertyNamingPolicy = null }, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using Stream stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using JsonDocument result = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            JsonElement errors = result.RootElement.GetProperty("errors");
            if (errors.GetArrayLength() > 0)
            {
                throw new InvalidOperationException($"Neo4j ingestion failed: {errors}");
            }
        }
    }
}
