using System.Net;
using System.Text.Json;
using RagShared;
using Xunit;

namespace RagSamples.Tests;

public sealed class GraphIngestionTests
{
    [Fact]
    public async Task IndexAsync_CreatesSchemaThenUpsertsCorpusBeforeWaitingForIndex()
    {
        using IngestionHandler handler = new();
        using HttpClient client = new(handler) { BaseAddress = new Uri("http://localhost:17474/") };
        Document document = new()
        {
            Id = "test-id", Service = "MotorService", Title = "Motor's calibration", Text = "Quoted \"text\""
        };
        Dependency dependency = new("NavigationService", "MotorService");

        await GraphIngestion.IndexAsync(client, [document], [dependency]);

        Assert.Equal(6, handler.Requests.Count);
        JsonElement[] statements = handler.Requests
            .Select(request => request.GetProperty("statements")[0]).ToArray();
        Assert.Contains("rag_sample_service_name_unique IF NOT EXISTS", statements[0].GetProperty("statement").GetString());
        Assert.Contains("rag_sample_document_id_unique IF NOT EXISTS", statements[1].GetProperty("statement").GetString());
        Assert.Contains("CREATE FULLTEXT INDEX rag_sample_document_text IF NOT EXISTS", statements[2].GetProperty("statement").GetString());
        Assert.Contains("'english'", statements[2].GetProperty("statement").GetString());
        string documentQuery = statements[3].GetProperty("statement").GetString()!;
        Assert.Contains("UNWIND $documents", documentQuery);
        Assert.Contains("MERGE (document:RagSampleDocument {id: item.Id})", documentQuery);
        Assert.Contains("SET document.title = item.Title, document.text = item.Text", documentQuery);
        Assert.Contains("MERGE (document)-[:DESCRIBES]->(service)", documentQuery);
        Assert.DoesNotContain(document.Title, documentQuery);
        JsonElement row = Assert.Single(statements[3].GetProperty("parameters").GetProperty("documents").EnumerateArray());
        Assert.Equal(document.Id, row.GetProperty("Id").GetString());
        Assert.Equal(document.Service, row.GetProperty("Service").GetString());
        Assert.Equal(document.Title, row.GetProperty("Title").GetString());
        Assert.Equal(document.Text, row.GetProperty("Text").GetString());
        Assert.Contains("MERGE (source)-[:DEPENDS_ON]->(target)", statements[4].GetProperty("statement").GetString());
        JsonElement edge = Assert.Single(statements[4].GetProperty("parameters").GetProperty("dependencies").EnumerateArray());
        Assert.Equal(dependency.From, edge.GetProperty("From").GetString());
        Assert.Equal(dependency.To, edge.GetProperty("To").GetString());
        Assert.Equal("CALL db.awaitIndex('rag_sample_document_text', 60)", statements[5].GetProperty("statement").GetString());
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, "{\"errors\":[{\"code\":\"Neo.ClientError.Statement.SyntaxError\",\"message\":\"Invalid query\"}]}")]
    [InlineData(HttpStatusCode.Unauthorized, "{}")]
    public async Task IndexAsync_StopsOnHttpOrCypherErrors(HttpStatusCode status, string body)
    {
        using IngestionHandler handler = new(status, body);
        using HttpClient client = new(handler) { BaseAddress = new Uri("http://localhost:17474/") };

        if (status == HttpStatusCode.OK)
        {
            InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(
                () => GraphIngestion.IndexAsync(client, SampleData.Documents, SampleData.Dependencies));
            Assert.Contains("Invalid query", error.Message);
        }
        else
        {
            HttpRequestException error = await Assert.ThrowsAsync<HttpRequestException>(
                () => GraphIngestion.IndexAsync(client, SampleData.Documents, SampleData.Dependencies));
            Assert.Equal(status, error.StatusCode);
        }
        Assert.Single(handler.Requests);
    }

    private sealed class IngestionHandler(HttpStatusCode status = HttpStatusCode.OK,
        string body = "{\"results\":[],\"errors\":[]}") : HttpMessageHandler
    {
        public List<JsonElement> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("/db/neo4j/tx/commit", request.RequestUri!.AbsolutePath);
            using JsonDocument payload = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            Requests.Add(payload.RootElement.Clone());
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }
}
