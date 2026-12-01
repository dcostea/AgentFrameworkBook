using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using RagShared;
using Xunit;

namespace RagSamples.Tests;

[Trait("Category", "Database")]
public sealed class GraphEnrichedSearchTests
{
    [DatabaseTheory]
    [InlineData("wheel calibration")]
    [InlineData("What depends on the service responsible for wheel calibration?")]
    [InlineData("WHEEL calibration!!!")]
    public async Task Search_ExpandsMotorSeedIntoDocumentsThatDoNotMatchTheKeywords(string question)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
        await using McpClient client = await McpSearch.ConnectAsync(timeout.Token);

        IReadOnlyList<SearchHit> hits = await McpSearch.GraphEnrichedAsync(client, question, 10, timeout.Token);

        Assert.Equal(["doc-2", "doc-1", "doc-8"], hits.Select(hit => hit.Id));
        Assert.Equal("Wheel calibration records", hits[0].Title);
        Assert.Contains("seven days", hits[0].Text);
        Assert.All(hits, hit =>
        {
            Assert.Equal("graph-enriched", hit.Source);
            Assert.True(double.IsFinite(hit.Score) && hit.Score > 0);
            Assert.StartsWith("Seed [doc-2] Wheel calibration records; ", hit.Evidence);
            Document document = Assert.Single(SampleData.Documents, document => document.Id == hit.Id);
            Assert.Equal(document.Text, hit.Text);
        });
        Assert.EndsWith("MotorService (DEPENDS_ON; 0 hops)", hits[0].Evidence);
        Assert.EndsWith("NavigationService -> MotorService (DEPENDS_ON; 1 hops)", hits[1].Evidence);
        Assert.EndsWith("MaintenanceService -> NavigationService -> MotorService (DEPENDS_ON; 2 hops)", hits[2].Evidence);
        Assert.Equal(hits[0].Score / 2, hits[1].Score, 12);
        Assert.Equal(hits[0].Score / 3, hits[2].Score, 12);
        Assert.DoesNotContain("calibration", hits[1].Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("calibration", hits[2].Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(hits, hit => hit.Id == "doc-3");
    }

    [DatabaseFact]
    public async Task Search_SmokeSeed_StopsAtTwoIncomingHops()
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
        await using McpClient client = await McpSearch.ConnectAsync(timeout.Token);

        IReadOnlyList<SearchHit> hits = await McpSearch.GraphEnrichedAsync(client, "smoke", 10, timeout.Token);

        Assert.Equal(["doc-3", "doc-2", "doc-1"], hits.Select(hit => hit.Id));
        Assert.All(hits, hit => Assert.StartsWith("Seed [doc-3]", hit.Evidence));
        Assert.EndsWith("NavigationService -> MotorService -> SafetyService (DEPENDS_ON; 2 hops)", hits[2].Evidence);
        Assert.DoesNotContain(hits, hit => hit.Id == "doc-8");
    }

    [DatabaseFact]
    public async Task Search_MultipleTextMatches_StillUsesOneSeedAndStableOrdering()
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
        await using McpClient client = await McpSearch.ConnectAsync(timeout.Token);

        IReadOnlyList<SearchHit> hits = await McpSearch.GraphEnrichedAsync(client, "calibration suspicious", 10, timeout.Token);
        IReadOnlyList<SearchHit> repeated = await McpSearch.GraphEnrichedAsync(client, "calibration suspicious", 10, timeout.Token);

        Assert.Equal(3, hits.Count);
        Assert.Contains(hits[0].Id, new[] { "doc-2", "doc-3" });
        Assert.All(hits, hit => Assert.StartsWith($"Seed [{hits[0].Id}] {hits[0].Title}; ", hit.Evidence));
        Assert.Equal(hits.Count, hits.Select(hit => hit.Id).Distinct().Count());
        Assert.Equal(hits, repeated);
    }

    [DatabaseFact]
    public async Task Search_EqualHopScores_AreOrderedByDocumentId()
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
        await using McpClient client = await McpSearch.ConnectAsync(timeout.Token);

        IReadOnlyList<SearchHit> hits = await McpSearch.GraphEnrichedAsync(client, "position estimates", 5, timeout.Token);

        Assert.Equal(["doc-6", "doc-1", "doc-5", "doc-8"], hits.Select(hit => hit.Id));
        Assert.All(hits, hit => Assert.StartsWith("Seed [doc-6]", hit.Evidence));
        Assert.Equal(hits[1].Score, hits[2].Score);
        Assert.EndsWith("MissionService -> LocalizationService (DEPENDS_ON; 1 hops)", hits[2].Evidence);
        Assert.EndsWith("MaintenanceService -> NavigationService -> LocalizationService (DEPENDS_ON; 2 hops)", hits[3].Evidence);
    }

    [DatabaseTheory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(10, 3)]
    [InlineData(100, 3)]
    public async Task Search_LimitsEnrichedDocumentsAfterSelectingTheSeed(int top, int expectedCount)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
        await using McpClient client = await McpSearch.ConnectAsync(timeout.Token);

        IReadOnlyList<SearchHit> hits = await McpSearch.GraphEnrichedAsync(client, "calibration", top, timeout.Token);

        Assert.Equal(expectedCount, hits.Count);
        Assert.Equal(new[] { "doc-2", "doc-1", "doc-8" }.Take(expectedCount), hits.Select(hit => hit.Id));
    }

    [DatabaseTheory]
    [InlineData("")]
    [InlineData(" \t\n")]
    [InlineData("?!*:\"\\()[]{}+-")]
    [InlineData("the and or")]
    [InlineData("zzzxqvnonexistent93")]
    [InlineData("' OR true //")]
    public async Task Search_NoUsableTermsOrMatches_ReturnsEmpty(string question)
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
        await using McpClient client = await McpSearch.ConnectAsync(timeout.Token);

        Assert.Empty(await McpSearch.GraphEnrichedAsync(client, question, 10, timeout.Token));
        Assert.Equal("doc-2", (await McpSearch.GraphEnrichedAsync(client, "calibration", 1, timeout.Token))[0].Id);
    }

    [DatabaseFact]
    public async Task Search_MalformedDirectLuceneQuery_IsAnErrorNotAnEmptyResult()
    {
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(20));
        await using McpClient client = await McpSearch.ConnectAsync(timeout.Token);

        CallToolResult result = await client.CallToolAsync("search_graph_enriched",
            new Dictionary<string, object?> { ["query"] = "\"", ["top"] = 3 }, cancellationToken: timeout.Token);

        Assert.True(result.IsError);
        Assert.Throws<InvalidOperationException>(() => McpSearch.ReadHits(result, allowNullResult: true));
    }
}
